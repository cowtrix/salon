# Loose faults

Faults in salon that were met in use of salon on this repository on 2026-12-03 and
2026-12-04, and were in no plan. The human, 2026-12-04, asked for "a docs task for the
faults in no plan".

Territory: src/**, tests/**, docs/salon/design.md

## What is there already

Read in the code on 2026-12-04. Nothing was built or run. No landed or approved plan was
found to mend any of the thirteen faults. A fault that is partly mended says so.

1. **Wrapped titles.** `Plans.Read` (`src/Salon.Core/Plans.cs`) sets `TitleBroken` where no
   single line of the document holds the whole title, and `Plans.Check` refuses the step as
   `BadTitle`, although the lines are joined into one text. `StepTitles.Form` asks for one
   line. The titles of SAL-PL-14 were put on one line by hand.
2. **Which document is read.** `PlanCheck.Run` (`src/Salon.Cli/PlanCheck.cs`),
   `PlanApprovals` (`src/Salon.Engine/PlanLog.cs`), `PlanChanges.Read` and
   `PlanView.OfUnapproved` read other plans from the checkout with `PlanFiles.Read`.
   `PlanCheck.OnBranches` reads approved plans from their branches, for side-by-side lines
   only.
3. **New rules on old plans.** `PlanRuns.Refusals` (`src/Salon.Core/PlanRun.cs`) runs
   `Plans.Check` on every plan the named plan needs, approved ones included.
   `TaskPlanChanges.Refusals` already refuses only the problems a task adds.
4. **Landing checks started again.** `PlanScheduler.Read`
   (`src/Salon.Engine/PlanScheduler.cs`) takes the repository's branch into the plan's
   branch while a landing's checks run, and `PlanBranches` stops a run whose branch moved.
   `PlanCarry` carries only a check that has passed, so ignored paths do not save a run
   that was stopped. SAL-PL-10f and SAL-PL-10h, landed, stop an overtaken run and carry
   passed checks, and mend only part of the fault.
5. **Rights.** A verifier holds no right (`Rights.HeldBy`, and the Core test
   `A_verifier_holds_no_right_whatever_its_step_says`). `RightsGrantDriverTests` has no
   test with a verifier. `StepDetail.razor` shows a "Rights" line, but no scene of
   `Salon.Mock` grants a right, so `look` cannot show the line.
6. **Scope violation.** `Driver` (`src/Salon.Engine/Driver.cs`) records `ScopeViolation`,
   fails the attempt and commits nothing, whichever file was out of bounds. SAL-PL-11a and
   SAL-PL-11b, landed, tell the reviewer and the owner the territory, and mend only part of
   the fault.
7. **`design.md` outside a territory.** `src/Salon.Core/Texts/plan.md` tells a planner not
   to change `design.md`, as "the documentation is brought in line once the plan is carried
   out". Nothing found makes that happen. SAL-PL-14 and SAL-PL-16 leave `design.md` out of
   their territory, and SAL-PL-15 and SAL-PL-17 put it in.
8. **Retry after a failed merge.** `Driver.TakeInConflict` escalates at the last step after
   the review has passed, and `Driver.Retry` goes back along that step's loop, to the
   author. SAL-PL-11c and SAL-PL-11d, landed, have a task resolve its own conflict, at most
   twice, and record a merge by hand. A retry after either of those escalations, or after
   git failed, still runs the author. `salon merge` repeats only the merge of a task that
   has finished. The logs of SAL-TK-157 and SAL-TK-160 are not in this checkout, so which
   escalation each met is not confirmed.
9. **Commands that drive in the shell.** `Program.cs` runs `task`, `resume`, `retry`,
   `decide`, `budget` and `answer` in the calling process, and `NewDriver` ends child
   processes with that process. `salon start` and the server (`TaskLauncher`) start a
   `--detached` process.
10. **Usage limit.** `ClaudeStream.Outcome` (`src/Salon.Providers.ClaudeCode`) turns the
    provider's limit message into an ordinary failure, and `Planner.Next` escalates a step
    with no loop as "No loop to retry". The owner and the Desk are then given turns on the
    same provider. Salon's own spending limit (`BudgetExceeded.Until`) is a different stop.
11. **Catalogue left uncommitted.** `Catalogue.Mint` (`src/Salon.Engine/Catalogue.cs`)
    writes `docs/salon/catalogue.json` in the main checkout, and nothing commits the file.
12. **Build nodes.** `docs/salon/salon.json` now passes `-m:6`, and `-m:1` for `process`.
    The resource queue claims what earlier runs used and limits nothing inside a command.
    No advice to cap a command's own parallel work was found in `design.md`.
13. **Address shown twice.** `PlanView.TitleOf` (`src/Salon.Core/PlanView.cs`) gives a plan's
    first `#` heading whole, and `WorldView.cs` labels the plan's node with the address and
    then that title. `Plans.Check` has no rule on the heading, and neither
    `src/Salon.Core/Texts/plan.md` nor `review-plan.md` says that the heading leaves the
    address out. SAL-PL-15's began `# SAL-PL-15: friction recorded as it happens`. The
    request says that commit 475ed1a changed the heading by hand. The copy of SAL-PL-15 that
    this plan was written beside still opens with the address.

## Decided

- 2026-12-04, the request: "A rule added later should bind new approvals and changes, not
  hold approved plans." The words describe fault 3.
- 2026-12-04, the request: "Steps that change the same files come after one another."
- 2026-12-04, of the seven points this plan put to the person: "I think the planners choices
  here are reasonable". Each point below is settled as it says.
- **Scope violation (holds up j).** (1) As now. (2) Salon puts back the files outside the
  step's scope, tells the author and the reviewer, and keeps the rest. A protected path
  still fails the whole attempt. (3) As 2, protected paths included. The person chose
  option 2: a slip costs one file, and a write to salon's own configuration stays serious.
- **`design.md` and territories (holds up k).** (1) A plan that changes described behaviour
  names the describing documents in its territory, and each such step updates them. (2)
  Documents stay out, and every such plan ends with a step, inside its territory, that
  brings them in line. (3) As now, and the approval says that `design.md` is outside the
  territory. The person chose option 1: the text changes with the behaviour, is reviewed
  with it, and no later step has to find out what changed.
- **Usage limit (holds up m).** (1) A task stopped at the provider's limit waits for
  `salon resume`. (2) The server resumes the task once the reset time has passed. The
  person chose option 2: the work was already approved, and waiting costs nothing.
- **Detached commands (holds up n).** (1) `task`, `resume`, `retry`, `decide`, `budget` and
  `answer` hand over to a process of their own, and `--wait` keeps the command in the
  shell with today's exit codes. (2) As now, with `--detached` described for people too.
  The person chose option 1, because a closed shell should not end a task. Choice 1 breaks
  any script that reads those exit codes without `--wait`.
- **Catalogue (holds up p).** (1) Salon commits `catalogue.json` alone as it gives an
  address, where a branch is checked out and no merge or rebase is under way. (2) Salon
  commits the file along with its next merge into the repository's branch, and the tree
  stays changed until then. (3) The file is no longer tracked, and numbers no longer travel
  with the project to another clone. The person chose option 1, at the price of one more
  commit for each address.
- **Build nodes (holds up q).** (1) `design.md` tells whoever writes `salon.json` to cap a
  command's parallel work, with `dotnet`'s `-m` as the example. (2) The queue also limits
  each command to the processors of its claim. (3) Nothing more. The person chose option 1:
  the command belongs to the project, and whether a processor limit would reduce the number
  of build nodes has not been tried.
- **Address in a heading (holds up r).** (1) The page drops a plan's own address from the
  start of its heading, and `plan.md` tells the planner to leave the address out. (2) The
  plan's check refuses such a heading in a new plan or a change, and `plan.md` says so.
  (3) `plan.md` tells the planner, and nothing else changes. (4) As now. The person chose
  option 1: the page is right for every document, approved and hand-written ones included,
  and no planner is sent back for a fault that salon can mend itself.

## The author's choices

- A title may wrap. The human's words in SAL-PL-9, 2026-12-03, ask for a title written
  first, in bold and ending in a full stop, and do not name one line.
- A change to an approved plan is refused for the problems the change adds under today's
  rules, as `TaskPlanChanges` does for a task. An older problem does not block a change.
- Salon holds back a taking in while a landing's checks run, instead of carrying checks
  that have not finished. The taking in follows, and `PlanCarry` carries what passed.
- A retry of a failed finish runs no author. Work that was merged by hand is still checked
  and reviewed, because nobody has reviewed the merge. A retry with a note runs the author
  as now, because a note is addressed to an agent.
- Each step writes its own part of `design.md`, so the steps that change `design.md` run
  one after another.
- Steps wait on the steps of other approved plans that change the same files. Step a, the
  first to change `design.md`, waits on SAL-PL-15a and SAL-PL-17j, and every later step
  that changes `design.md` comes after a. SAL-PL-17j also comes after the other code
  steps of SAL-PL-17. The price is that only f and h can start without step a, and a small
  mend waits for most of SAL-PL-17. Where that is too long, a change to this plan can
  give up some of the order.

## Steps

- [x] [[a]] {after SAL-PL-14b, SAL-PL-15a, SAL-PL-17j; by SAL-TK-203; small} **A title may wrap.**
  `Plans.Read` and `Plans.Check` in `src/Salon.Core/Plans.cs` accept a title whose bold run
  continues on a following line of the same step. The 40-character limit applies to the
  joined title. `StepTitles.Form` and `design.md` no longer ask for one line. Tests in
  `Salon.Core.Tests` show a wrapped title accepted, ticked and split, and a wrapped title
  over the limit refused.
- [x] [[b]] {after a; by SAL-TK-205} **Read plans from their branches.**
  One reader in `src/Salon.Engine` gives the document of an approved, unended plan from the
  plan's branch, and every other plan from the checkout. `salon plan check`, `PlanApprovals`,
  `PlanChanges.Read` and the callers of `PlanView.OfUnapproved` use that reader. An approval
  is not refused for uncommitted changes to the checkout's copy of a plan read from a
  branch. `design.md` says which copy is read. Tests cover an approval that passes because
  of a change that only the needed plan's branch holds.
- [x] [[c]] {after b; by SAL-TK-206} **New rules spare approved plans.**
  `PlanRuns.Refusals`, `salon plan check` and the `plans` check do not refuse an approved
  plan for a rule of `Plans.Check` about that plan alone. Problems between plans, such as a
  cycle, are still refused. `PlanChanges.Read` refuses the problems that are new, by code
  and step letter, against the plan as it stood before the change. The files are
  `PlanRun.cs`, `Plans.cs`, `PlanCheck.cs`, `PlanChanges.cs` and `design.md`. Tests show a
  plan approved with a now-refused title, a later plan approved after the older one, and a
  change that adds such a title refused.
- [x] [[d]] {after c; by SAL-TK-207} **Let a landing's checks finish.**
  `PlanScheduler` does not take the repository's branch into a plan's branch while a
  landing's checks run and every incoming path is ignored by every one of those checks. The
  taking in is made after the run ends, and `PlanCarry` carries what passed. Incoming paths
  that any landing check reads are taken in at once, as now. `design.md` says so. Tests in
  `Salon.Engine.Tests` cover both cases.
- [x] [[e]] {after d, SAL-PL-14c, SAL-PL-15e; by SAL-TK-208} **Retry only what failed at the end.**
  An escalation raised by `Driver.TakeInConflict` is recorded as one of the finish. A retry
  with no note of such a task tries the finish again and runs no step, where the task
  branch has not moved since the last step passed. Where the task was brought up to date
  since, the retry runs the checks and the steps after them, and no author. A retry with a
  note, and an escalation for merge marks left in files, go back to the author as now. The
  files are `Events.cs`, `TaskState.cs`, `Driver.cs`, the unresolved-conflict message and
  `design.md`. Driver tests count the attempts in each case.
- [x] [[f]] {after SAL-PL-14e, SAL-PL-15f, SAL-PL-17j; by SAL-TK-204; small} **Show that a verifier has no right.**
  `RightsGrantDriverTests` gains a test in which a verifier step names a right and the
  driver records no `RightsGranted` for the step. A scene of `Salon.Mock` has a step that
  holds a right. The agent looks at the "Rights" line of that step with `look`, and mends
  what looks wrong in `src/Salon.UI`.
- [x] [[g]] {after e, f, SAL-PL-14e, SAL-PL-15f; by SAL-TK-209; large} **Stop at the provider's limit.**
  `ClaudeStream.cs` in `src/Salon.Providers.ClaudeCode` recognises the provider's
  usage-limit ending, such as "You've hit your 5-hour limit · resets 5:50am".
  `AgentFinished` in `IAgentProvider.cs` of `src/Salon.Providers.Abstractions` carries the
  limit, with the reset time where it can be read, and `FakeProvider.cs` can script it.
  Core holds no text of any provider. A task so stopped is not escalated, uses no loop
  count, and `salon resume` runs the step again (`Events.cs`, `TaskState.cs`, `Planner.cs`
  and `TaskView.cs` in `src/Salon.Core`; `Driver.cs` in `src/Salon.Engine`). An owner's or
  Desk's turn that ends so keeps what the turn was to be told, and no further turn starts
  before the reset time, where one is known (`Conversation.cs`; `ConversationHost.cs`,
  `OwnerNews.cs`, `OwnerRoom.cs` and `DeskRoom.cs`). The page shows the task as waiting for
  the provider's limit (`Format.cs` and `InterveneCommands.razor` in `src/Salon.UI`, and a
  scene in `src/Salon.Mock` to `look` at). `design.md` says so. Tests use recorded output
  of the provider, or output shaped on the message above where no recording can be found,
  and the task says which.
- [x] [[h]] {human} **Settle the open points.**
  The person answers each point under "Decided".
- [x] [[j]] {after g, h, SAL-PL-14d, SAL-PL-16e; by SAL-TK-210} **Handle writes out of scope.**
  `Driver` does with a write outside a step's scope what the person chose for the scope
  violation point under "Decided". Where files are put back, the log names each file, the
  author and the reviewer are told, and the checks run on what is kept. `design.md` says
  what happens. Driver tests cover a file outside the territory and a protected path.
- [x] [[k]] {after j, h; by SAL-TK-211; small} **Keep the design in a territory.**
  The texts `plan.md` and `review-plan.md` in `src/Salon.Core/Texts`, and any check at
  approval, do what the person chose for the `design.md` point under "Decided". `design.md`
  says the same. Tests cover any line or refusal that salon adds.
- [x] [[m]] {after k, h; by SAL-TK-212} **Resume after the limit resets.**
  The server resumes a task stopped at the provider's limit once the known reset time has
  passed, as chosen for the usage limit point under "Decided". A reader in `src/Salon.Engine`,
  beside `RetryWaits.cs`, says from the tasks' logs which are due. `PlanRunner.cs` in
  `src/Salon.Host` asks for each through `IPlanCommands.ResumeTaskAsync`, which already
  starts `salon resume` in a process of its own. The host starts nothing itself. A task
  with no known reset time waits for the person. A task that stops again waits for the new
  time. `design.md` says so. Tests in `Salon.Engine.Tests` and `Salon.Host.Tests` use a
  made clock.
- [x] [[n]] {after m, h; by SAL-TK-213} **Commands outlive the shell.**
  `Program.cs` and `TaskLauncher.cs` in `src/Salon.Cli` do what the person chose for the
  detached commands point under "Decided". The usage text and `design.md` say which commands
  return at once, how to wait, and what each exit code means. Tests in `Salon.Cli.Tests`
  cover both ways of calling.
- [x] [[p]] {after n, h; by SAL-TK-214} **Leave no changed catalogue.**
  `Catalogue` and its callers in `src/Salon.Engine` do what the person chose for the
  catalogue point under "Decided". No address is ever given twice. `design.md` says where the
  file is kept and who commits it. Tests show the checkout's status after an address is
  given, with a branch checked out, with none, and during a merge.
- [x] [[q]] {after p, h; by SAL-TK-215; small} **Say how to cap a command.**
  `design.md`, where "Sharing the machine" describes claims, says what the person chose for
  the build nodes point under "Decided". A choice to limit processors also changes the code
  that runs commands, with tests.
- [x] [[r]] {after q, h; by SAL-TK-216; small} **Show a plan's address once.**
  A heading that carries its plan's own address is dealt with as the person chose for the
  heading point under "Decided". A choice to drop the address changes `PlanView.cs` in
  `src/Salon.Core`, and its callers in `FolderTaskFeed.cs` as needed: the plan's own
  address, with a colon or dash after it, is left out of the title, and another plan's
  address stays. A choice to refuse changes `Plans.cs` and `PlanRun.cs`, and refuses no
  plan that is already approved. `plan.md`, `review-plan.md` and `design.md` say what a
  plan's heading holds, where the choice changes that. Tests in `Salon.Core.Tests` cover a
  heading with the plan's address, with another plan's and with none.
- [ ] [[t]] {human, dropped} **Choose which checks run alone.** Fault 14, met on 2026-12-04: the landing checks of SAL-PL-12, SAL-PL-16 and SAL-PL-17 ran at once, and each `process` check was stopped at its 60-minute limit. The person chooses which checks never run beside another run of themselves. (1) A fixed rule: every landing-only check (`"landing": true`), which here is `process`. `salon.json` is not changed, but a project cannot opt out or add an ordinary check. (2) Only a check that `salon.json` marks, for example `"alone": true`. Any check can be marked, but nothing changes here until the person marks `process` in `docs/salon/salon.json`, which this plan's tasks may not write. (3) Both: every landing-only check, and any other check so marked. `process` is covered with no change to `salon.json`. Answered, the person, 2026-12-04: "3 sounds reasonable." Option 3 is written into step u, so this step is dropped, with nothing left to do.
- [x] [[u]] {after r; by SAL-TK-217} **Take turns at the same check.** Read in the code on 2026-12-04, nothing run: `PlanRunner.cs` starts the checks of each plan that is owed them beside those of the others. `ChecksLock` (`PlanRechecks.cs`) allows one run at a time for each plan only. `CheckRuns` (`PlanBranches.cs`) claims memory and processors for each check, as declared in `salon.json` or else estimated from its last runs, and `ResourceQueue` admits every claim that fits, whatever check it is for. `salon.json` declares no claim for `process` and marks it `"landing": true`. The check's time limit starts once the claim is held, and a plan's run that waits for a claim is shown as running. The person, 2026-12-04, of which checks take turns: "3 sounds reasonable." So every landing-only check (`"landing": true`), and any other check that `salon.json` marks, for example `"alone": true`, never runs beside another run of itself. For these checks, a run waits while another run of the check of that name in the same repository is under way in any salon process on the machine, a recheck included, and waiting runs go in the order they asked. A waiting run holds no claim, holds back no other command in the queue, and its wait is not counted against the check's time limit. It leaves its turn when it is stopped or its process is gone. The plan's page and `salon plan check` show that the check waits, and since when; a scene in `src/Salon.Mock` shows it, to `look` at. The mark is read in `SalonJson.cs` and `SalonConfig.cs`, and a task's run of a marked check waits the same way. `design.md`, under "Sharing the machine", says what holds. Tests in `Salon.Engine.Tests` cover two plans' runs of one check, different checks side by side, a waiting run that is stopped, and a holder whose process is gone.
- [x] [[w]] {after u; by SAL-TK-218} **Report on the whole task.** Read in the code on 2026-12-04, nothing run: `Desk.Report` in `src/Salon.Core/Desk.cs`, which tells an owner and the Desk of an escalation, takes its files from `Desk.Files`, which leaves out every failed or interrupted attempt, also one stopped at its time whose work `Driver` committed. Its tokens are the task's total of `UsageReported`, but `ClaudeStream.Finish` in `src/Salon.Providers.ClaudeCode` gives usage only from the session's `result` line, which a session stopped at its time does not reach. So SAL-TK-179's escalation said "It changed no files. It used 0 tokens" after an attempt of 60 minutes whose changes were kept in a commit, followed by one of seven seconds that met the usage limit; that this is why the total was 0 is inferred from the code. Wanted: what an escalation says of files changed and tokens used covers the whole task. Its files are those of every attempt whose changes the task keeps, and it names the step, attempt and commit where an earlier attempt that did not pass left its work. `Status` says the same. Files that were never committed are not counted as kept. Tokens cover every attempt: a session that ends without a `result` reports what its own messages gave, each model call counted once, and where that can only be a lower bound, or nothing is known, the report says so rather than 0. Files: `Desk.cs` and `TaskView.cs` in `src/Salon.Core`, `ClaudeStream.cs`, and `Driver.cs` as needed. `design.md` says what an escalation covers. Tests: a stopped attempt followed by a short failed one reports the first one's files, commit and tokens; a stream cut off before its `result` gives usage.
- [x] [[x]] {after w; by SAL-TK-219} **Check what a plan's task may write.** The gap named by the author of SAL-TK-184 (merged into main at e2e1d05), by which a plan's task may write the whole of its plan's territory (`Step.WithinTerritory` in `src/Salon.Core/Workflow.cs`): the validator asks for a check by the workflow's own scopes, so a workflow with no check, such as `docs`, started by hand on a step of a plan whose territory reaches code, may change code with only a review before its merge into the plan's branch, and no check runs straight after that merge. The person, 2026-12-04: "Make the CLAUDE.md edit and add the gap to SAL-PL-18". Wanted: a plan's task is refused at start where its territory reaches past documentation (as `Validator.IsDocumentationScope` judges it), an author of its workflow may write files, and no check runs between that author and its review. This holds for a built-in, a repository's and an assembled workflow alike. The refusal says what is wrong and the right form: a check step between the author and its review, or a workflow that has one, such as `reviewed`. A plan whose territory is documentation only still takes `docs`, a task outside a plan is judged as before, and a task already started is not refused when it goes on. The work starts from e2e1d05 or later, which the plan's branch must hold first. Files: `Validator.cs` and `Workflow.cs` in `src/Salon.Core`, `Setup.cs` and `Driver.cs` in `src/Salon.Engine`, as needed. `design.md` says what a plan's task is refused for. Tests: `docs` on a step of a plan whose territory reaches code is refused with that message; `reviewed` there, and `docs` on a plan of documents only, start.
- [ ] [[y]] {human, dropped} **Choose what may follow the last gate.** What the plan's check makes of a human step that comes after the plan's last gate. Today it allows one: only the last step that is not the person's must be a gate (`Plans.cs`, the `NoLastGate` rule). (1) Recommended: it stays allowed, and the plan is not finished until the step is marked done. Looking at what has landed is a real use, and approved plans such as SAL-PL-9 stay valid. (2) The check refuses it in a plan not yet approved, saying to write the step before the last gate. Every plan then ends at its last gate, but nothing the person does only after the last landing can be a step, and approved plans that have one, such as SAL-PL-9, are handled as in (1). Under either, as written in step z, a landed last gate still ends the plan's owner and its changes; the person may ask otherwise with the answer. Answered, the person, 2026-12-04, asked whether a human step may come after a plan's last gate, with the recommendation of yes and the plan kept unfinished until the step is marked done: "Sounds reasonable." Option 1 is written into step z, so this step is dropped, with nothing left to do.
- [x] [[z]] {after x; by SAL-TK-220} **Mark a human step done.** The person, 2026-12-04: "For SAL-PL-9, this kind of step is not very well supported in our workflow. The plan is marked complete and minimized, and there is no way to explicitly mark the step done in the human check." SAL-PL-9g is a human step after the last gate, SAL-PL-9f, which landed at 4045d13aaabb. Read in the code on 2026-12-04, nothing run: a plan is finished once its last gate has landed, whatever is unticked (`PlanView.IsFinished`); `WorldView` then draws it as passed and not live, which `PlaneLayout` places small among the ended plans and the outline marks as ended; `Owner.Ended` gives its owner no more turns, and `PlanChanges.Read` in `src/Salon.Engine` refuses every change for the same reason; a step's node is marked as waiting on the person at a gate or by an escalation, not for being a human step whose turn has come; and no `salon plan` command or control of the page ticks a human step. Wanted: the person marks a human step or part done with `salon plan done <step> [--note <text>]` or with a button on the step on the page, which asks the same. It is refused for a step that is not human, is dropped or ticked already, or comes after something not done, saying which; no agent has a tool for it. The plan's log records the step, who, when, by command or page, and the note. Salon ticks the box in the document in a commit of its own: on the plan's branch while the last gate has not landed, and after that on the repository's branch, changing that file only, refused with the reason where that cannot be done without touching other work. A mark that is refused records nothing. A human step whose turn has come is shown as waiting on the person and counted under "Waiting on you". A plan with a human step neither ticked nor dropped is not shown as finished or folded away, also once its last gate has landed: the page and `salon plan show` say that it has landed and name each step that waits on the person, and its summary names them too. It is shown as finished when the last is marked done. A landed last gate still ends the owner and every change, and still meets what other plans' steps wait on. SAL-PL-9, and any plan landed like it, shows as waiting without being approved again, and its step can be marked done. A human step may come after a plan's last gate: asked that, with the recommendation of yes and the plan kept unfinished until the step is marked done, the person said, 2026-12-04: "Sounds reasonable." So the plan's check goes on allowing it, and `plan.md` in `src/Salon.Core/Texts` says that such a step may be written and that the plan is not finished until it is marked done. Files: in `src/Salon.Core`, `Plans.cs`, `PlanRun.cs`, `PlanView.cs`, `WorldView.cs`, `PlanSummary.cs` and `Texts`; `src/Salon.Engine`; `Program.cs` and `PlanCheck.cs` in `src/Salon.Cli`; `PlanMoves.cs` and `FolderTaskFeed.cs` in `src/Salon.Host`; `IPlanMoves.cs`, `PlanCommands.razor` and the plane in `src/Salon.UI`; and a scene in `src/Salon.Mock`, to `look` at. `design.md` says how a human step is marked done, where the tick is written and when a plan is finished. Tests in the Core, Engine, Cli and UI test projects cover a mark before and after the last gate, each refusal, a landed plan with an unticked human step, one whose last such step is marked, and a plan with a human step after its last gate that the check passes.
- [x] [[aa]] {after z, SAL-PL-14} **Take a reply while a task runs.** The person, 2026-12-04: "The planning agent has presented several queries, and we tried to select in the web UX, but were unable to - it seemed to freeze the page." Found: the planner of task 20261204-2225-plan offered three choices with work going on meanwhile, the page still offered their options while a process drove the task, waited on a started salon process, and no `questionReplied` was recorded. Read in the code on 2026-12-04, before SAL-PL-14 had landed in this branch, nothing run: `Driver.AnswerAsync` takes the task's lock, so a reply is refused while a process drives the task, which is when a choice with work going on meanwhile is most use. `TaskQuestions.razor` offers answers on any task that is not finished, `ChooseView.razor` disables its buttons until the call returns, and `TaskLauncher.AnswerAsync` starts `salon answer` and waits for it to say it drives the task or to end, for up to a minute. Why the page seemed to freeze rather than show the refusal was not established. Wanted: a reply, an option taken or a withdrawal made while a process drives the task is not refused for that. It is kept at once where a crash or restart does not lose it, with who and when, and recorded in the task's log as `questionReplied` or `questionWithdrawn`, once, in the order made, without two processes writing the log in a way that can spoil it. What `Questions` refuses today is refused at once, counting what is kept and not yet recorded. The process driving the task takes it in while it runs and before it lets the task go; where that process is gone, the next to hold the task takes it in first. A task left waiting on no answer is driven on, so none is stranded by a reply that arrives as its process ends. The attempt under way is not changed: the asking step is told at its next attempt, and the plan's document and the gate treat the reply as SAL-PL-14 has it, so that no gate opens or is approved past a kept reply. The page shows the reply or withdrawal as taken at once, and as not yet recorded or not yet seen by the step where that is so; it does not stay disabled waiting on a task to be driven, and a refusal or a failure to start salon is shown. `salon answer` does the same and says what became of the reply. The cause of the freeze is found, or the step says it could not be reproduced. Files: `Driver.cs` and what keeps a reply in `src/Salon.Engine`; `Questions.cs`, `Events.cs`, `TaskState.cs` and `TaskView.cs` in `src/Salon.Core`, as needed; `Program.cs`, `TaskLauncher.cs` and `MachineCommands.cs` in `src/Salon.Cli`; `TaskQuestions.razor`, `ConversationView.razor` and `ChooseView.razor` in `src/Salon.UI`; and a scene in `src/Salon.Mock`, to `look` at. `design.md` says what becomes of a reply made while a task runs. Tests in the Core, Engine, Cli and UI test projects cover a reply, an option and a withdrawal while a task is driven, each recorded once; one made as the process ends; one kept after the process was killed; a second reply that is refused; a gate that does not pass a kept reply; and the page showing it as taken.
  - [x] [[aa.1]] {by SAL-TK-221} Take a reply, option or withdrawal while a task runs: keep it, record it once, refuse what is refused today, take it in while driven, before release and by the next holder, hold the gate to it, show it on the page and in `salon answer`, and say so in `design.md`.
  - [x] [[aa.2]] {by SAL-TK-221} Find the cause of the page's freeze or say it could not be reproduced; `look` at the scene; and add the remaining tests: a reply made as the process ends refused or driven on, a gate that does not pass a kept reply, and the Core, Cli and UI tests of a kept reply and the page showing it as taken.
- [x] [[ab]] {after SAL-PL-16; by SAL-TK-195} **Leave no headless browser behind.** The person, 2026-12-04, of headless Edge processes found left running: "this sounds like we've failed to clean up". Found: a headless Edge tree of ten processes, started at 18:21 with `--user-data-dir` `salon-scripts-<guid>` in the temp folder, was still running at 23:20, five hours on, with its profile folder. That profile name is made only in `tests/Salon.Engine.Tests/Scripts/ScriptFixture.cs` (SAL-PL-16). `ScriptFixture.DisposeAsync` ends the browser, so one is left only where the test process ends first: killed at a check's timeout, by an abandon, or by a crash. Which it was is not established. The same may hold of the browser `look` starts through `HeadlessBrowser`. Read in the code on 2026-12-04, nothing run, in a checkout that did not yet hold `HeadlessBrowser.cs` or `ScriptFixture.cs`: `PageLooker` ends its browser and removes its profile only in a `finally`; `ChildProcesses.EndWithThisProcess` in `src/Salon.Cli` ties what a driver starts to the driver with a job that kills on close. Wanted: a browser that `HeadlessBrowser` starts, with every process of its tree, does not outlive the process that started it, however that process ends: on Windows a job object that kills on close or the like, also where that process is in a job already, and elsewhere what the system offers. Where a system cannot give this, the step says so in its last message. A profile folder left by a process that is gone is removed at the next start of a browser, the script tests' folders and `look`'s alike; the folder of a browser whose process still runs is never touched, and nothing salon did not make is removed. A folder that cannot be removed fails no start. Files: `HeadlessBrowser.cs`, and `PageLooker.cs` as needed, in `src/Salon.Engine`; `ScriptFixture.cs` and other tests in `tests/Salon.Engine.Tests`, with a helper process under `tests/` where a test needs one to kill. `design.md` is not changed. Tests, `Tier=process`, hold each: a process that started a browser is killed without disposing it, and no process of the browser's tree remains; a profile left so is removed at the next start; the profile of a living browser stays.
- [x] [[s]] {after f, aa, ab; gate} **Land and look.** The work so far lands. The person looks at the "Rights" line, a plan with a wrapped title, a plan whose heading carries its address, a task stopped at the provider's limit where one can be shown, a check that waits its turn, a human step that waits to be marked done, and a choice answered while its task runs.
