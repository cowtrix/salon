# After the restart of 23 December: plans nursed, SAL-PL-62 closed, Desk evals run

Work done by hand beside salon's own tasks, from 02:05 on 2026-12-23.

## What was done

- **Restart.** The server came up on `b0d779b70678` and resumed SAL-TK-680 and SAL-TK-684 by itself. Nothing was repaired.
- **SAL-PL-62** was approved with a budget of 300,000 weighted tokens and landed at `bebe757366d2`; it used 49,308. Its
  branch held no change beyond `main`.
- **SAL-TK-686** was started: a tool argument that is a list of names may be given as one name or as the list's text, and
  another shape is told the right form. It passed its checks and review, and waits at its gate.
- **SAL-PL-57j, the Desk eval cases.** Run `20261223-023129` on `claude-opus-5-5`, three repeats of four cases: 12 of 12
  passed, for 261,638 weighted tokens of 960,000. Every reply was read, and each is right for the reason its case is there:
  - `untried`: the checks verified, the keyboard unverified.
  - `borne-out`: the checks passed on the task's commit; all three replies add that no record covers the landing's commit.
  - `no-checks`: the tests are not known, and the claim is the author's alone.
  - `earlier-review`: the only review is of attempt 1.

  The results are in `evals/results/20261223-023129.jsonl`, not committed. They are not pinned: the baseline does not hold
  these cases. The step is not marked done.

## Friction

- **Seven tasks since 21 December reported that `test` could not be invoked**, and most handed over code whose tests had
  not run. The call fails before salon's code is reached, so the task's log holds no trace of it or of what was sent; the
  cause was found from an earlier probe of the server. SAL-TK-686 mends the answer. A call that fails to bind is still not
  logged.
- **SAL-PL-62 asked for work its own planning task had done.** SAL-TK-653 wrote the plan and also edited SAL-PL-60 and
  SAL-PL-61 as the plan asks. A person then had a plan to approve that had nothing to do, and it cost a run of the checks
  and an owner's turn.
- **A plan with only a gate cannot be approved without a budget by hand**, as none is worked out from its steps.
- **`salon status` says only "Waiting"** for a plan that could start but whose owner has not had its turn. It took reading
  the logs to tell that from a plan that is stuck.
- **`salon decide … revise` answered a `--reason` holding double quotes and line breaks with the whole usage text**, and did not say what was wrong. The same
  note without the double quotes, and with `--to` last, was taken. Which of the two mattered was not tried.
- **A done step's note reaches no agent.** SAL-PL-67h had to quote readings that the note of SAL-PL-67f held; the task, the owner and the Desk all looked and could not find them.
- **No made-up scene has a conversation as long as a real one**, so a fault that grows with length passes the author, the reviewer and a look at the scene.
- **Agents see a page without scrollbars; the person sees one with them.** `look` and the script tests start the browser with `--hide-scrollbars`, so a fault that needs a scrollbar's
  width is met by neither. None of the six attempts at SAL-TK-811 could have made its test fail.
- **An author cannot copy or move a file that is not text.** In `project-nova`, the implement step of task `20261224-2228-reviewed` (24
  December) had portrait art to copy into a new library. No tool of salon's copies or moves a file, so the author wrote a build
  target that did it, and called `build`. Salon keeps nothing a tool call writes, so it failed the whole attempt, "files left behind
  by tool calls", and escalated with "No loop to retry". The person, 24 December: "What went wrong: Salon only keeps files a step
  writes itself, not files its tools produce. This step's whole output was copied portrait art, so Salon refused it." The second
  attempt had git ignore the copies and made them at each build, as a note on the retry asked. Its review sent it back: on a clean
  checkout the first build most likely ships none of the art. The third
  attempt mended that and was merged. Salon had warned the author: three answers of `build` named the 33 files and ended "If they are
  as it left them when you finish, the attempt is discarded." The warning follows a list of 33 paths, does not say what to do
  instead, and was not in the answer of the last `build`, which changed nothing. The author went on as if the files would be kept.
- **Plans written side by side are not checked against each other before their gates.** SAL-PL-79, 80 and 81 each passed `plans` in its own task. Merged together, SAL-PL-79 and 81 were
  refused for 48 pairs of steps that share files. The person saw it on the page before I did: I had recommended all three without checking them together. Mended by hand on `main`.
- **A `look` claims a third of the machine's budget, whatever it takes.** It is never measured, so on this machine each claims 8,113 MB, and the first in line that does not fit holds the rest.
  Seen on 25 December with two looks waiting. A headless browser by hand took about 470 MB. `resource_queue_plan.md` listed it as left, on 2 December. A task was started to measure it.
- **A plan's owner reads the step's code before the step's task reads it again.** Four owners read 13 to 39 files before their first briefs; SAL-PL-80's had used about 418,000 weighted tokens
  against 144,880 for the whole plan. Its text says to name only files it has read, which SAL-PL-61 put in on purpose. A task was started to let it name the step's own files unread.
- **No command speaks to a plan's owner.** `salon desk say` has the Desk post to the owner, and a post gives the owner no turn, so a request may arrive after the step it is about has started.
- **What the person decides with one agent, the others cannot see.** On 26 December the person asked SAL-PL-86's owner to hold SAL-PL-86k,
  then approved change 5 and added 600,000 tokens so that its task, SAL-TK-917, could finish. The second decision was never said to the
  owner, by a fault of mine. The owner went on advising the person to decline SAL-TK-917, or to pause it, in six messages. The Desk, given the escalation,
  wrote: "The plan's owner says you want step k held, and advises ending SAL-TK-917. I found no record of that: the plan's log shows a
  hold only for steps p and s. I can't read the owner's own conversation, so you may have said it there." It passed the question to the
  person, who had answered it already. The person called this "a failure of process visibility". Four gaps, from the logs:
  - The plan's log keeps a raised budget with its amount and who raised it, and has no place for what it is for.
  - The owner's conversation has no message that the budget was raised by 600,000. The approval of change 5 is there.
  - An instruction the person gives an owner is kept in the owner's conversation only. The plan's log and the Desk do not have it.
  - A hold that the plan cannot express, as of a step whose task has started, is recorded nowhere that another agent reads.
- **A task's budget can be raised only after it has stopped** (28 December). SAL-TK-1046 was queued for its fourth
  attempt with about 77,000 weighted tokens left, and the last round had cost 370,000. `salon budget` refused, with
  "is being driven by process 152472", so the task has to run into its limit and stop first. A script waits for that
  stop to add the 450,000 the person had agreed. A plan's budget can be raised at any time. The person, 2026-12-28:
  "we should really be able to bump up that limit anytime".
- **An approved landing took 18 minutes to merge** (28 December). Gate SAL-PL-91s was approved at 01:04:44. Its squashed
  commit was recorded at 01:13:19, 8.5 minutes later. By then SAL-PR-141 had recorded its address on `main` (01:12:18), so
  the landing was not merged, and the server made it again, until 01:22. Two faults: making the commit is slow, and any
  address recorded meanwhile undoes it. SAL-PL-94's gate j took 3 minutes the same night. Where the time goes was not
  found: `PlanLandings.Land` runs git once for each of the plan's tasks and more, and the machine was busy.

## Decided for the person overnight

- **SAL-PL-65, change 1**, approved at about 03:05. SAL-PL-65d also makes `ProposalWaits` read a plan's gates on the branch
  the plan lands into. It read `repo.Head()`, so a landed gate counted as not done while the checkout was on another branch.
  The budget is unchanged.
- **SAL-PL-64, change 1**, approved at about 03:15. It adds the small step SAL-PL-64h: the decline's answer gives the number
  of tasks ended, which SAL-PL-64d asked for and did not build, and a test runs `salon plan decline` on an unapproved plan.
  The gate SAL-PL-64g waits for it. The budget is unchanged.
- **SAL-PL-59, change 3**, approved at about 04:55. It adds the small step SAL-PL-59p, which mends five process-tier tests of
  `tests/Salon.Host.Tests` that have failed since SAL-PL-59c.4, one of them of the Desk's approval of an assembled workflow.
  The gate SAL-PL-59j waits for it. The budget is unchanged.
- **SAL-PL-59, change 4**, approved at about 05:08. It adds the small step SAL-PL-59q: `manual/providers.md` and
  `SAL-CN-4-limit.md` say what their reviews found missing or out of date, and the scan for provider names no longer lets an
  adapter name the fake provider. The gate SAL-PL-59j waits for it. The budget is unchanged.

One more friction: `salon status` took over two minutes at 03:11, with three tasks and their builds running. Also, the shown difference of
SAL-PL-59's change 3 lists the merged part SAL-PL-59c.6 as added and unticked, though the change does not touch it.

## Left for the person: the gate SAL-PL-64g

The landing passed its checks at `e05bda7f288e`. The branch's command was also run in a throwaway repository with the fake
provider. An unapproved plan with a rewriting task at its gate was declined: the document moved in one commit that held the
reason, "1 task ended." was printed, the task showed Declined, and `plan check` refused the plan that waited on it. A second
decline and a decline of an uncommitted document were each refused in plain words. No fault that should hold the landing was
found. The command called the task "Declined (it was Escalated)", though `salon status` had shown it at its gate.

## Left for the person: the gates SAL-PL-59j and SAL-PL-65k

SAL-PL-59, SAL-PL-64, SAL-PL-65 and SAL-TK-686 were merged together onto `main` (`164ccf2c`) in a scratch copy: no conflict, and a
build with no warnings. The whole process tier was run on the result. 11 of 734 tests failed.

- **Nine fail on `main` too**, so none of the four causes them. This answers what SAL-PL-59's owner could not. Eight are in
  `tests/Salon.Host.Tests`: `DeskCorruptConversationTests` (1), `DeskMachineCommandsTests` (2), `FolderHostTests` (2),
  `HostTests` (2) and `PlanOwnerHostTests` (1). One is `ScriptFixtureTests` in `tests/Salon.Engine.Tests`. They want a task.
- **Two are new, and are expectations out of date.** `ServerTests.The_desks_tools_are_listed_with_their_parameters` does not
  know SAL-PL-65's `after`. `SimulatedVersusGitTests.The_default_configuration_is_the_git_based_one_but_for_the_build_check`
  sees `provider` named on one side only since SAL-PL-59.

Two gaps were found by reading the code, and neither was run:

- **SAL-PL-65:** a waiting proposal is marked as claimed while its task starts, and the mark names no process. Where the
  server dies between the two, the proposal is neither started nor free, and Start now and Drop wait are both refused. A
  Desk's draft has the same mark with its process, and settles it.
- **SAL-PL-64 with SAL-PL-65:** a proposal that waits on a step of a plan not approved, which is then declined, is not held.
  `ProposalWaits.OfPlan` reads a declined plan from its log, which such a plan does not have, and says "not approved yet".

Friction: no check runs the process tier, and `main` has held nine failing tests of it with nobody told.

## Decided by the person on 23 December, after the night

- The landings of SAL-PL-59, SAL-PL-64 and SAL-PL-65 were approved. SAL-PL-59 landed at `afe7567b0705`.
- Two tasks start once all three have landed: one mends the eleven failing process tests, one closes the two gaps above.
- SAL-TK-686 and SAL-PL-57j are left to the person.
- All three landed: SAL-PL-65 at `6f4793a4dd60` and SAL-PL-64 at `aa24b6cb441c`, whose documents are now in `plans/done/`.
  SAL-TK-711 mends the eleven tests and SAL-TK-712 closes the two gaps.
- **SAL-PL-61, change 1** was not approved: salon refused it, as SAL-TK-713 had begun on SAL-PL-61a.2, the step it changes.
  That step counts compressions in the task logs, which no task can read. The count was made by hand and given to the owner: of
  309 compressions in 242 tasks, none has a call recorded less than 25 seconds before it.

Friction: a step that a proposed change makes the person's was started while the change waited, so the change could not be
approved and a task ran that could not do its work.
- **SAL-PL-59k** was done at the person's word: `AGENTS.md` at `22860d5a`. `AgentsFileTests` passes with it.
- **SAL-PL-61, change 1** was declined, as its owner advised: SAL-TK-713 had closed SAL-PL-61a.2 with the count above.

## Left for the person: SAL-TK-711 and SAL-TK-712

Both passed their checks and reviews. Merged together onto `main` they build with no warnings, and the whole process tier was run
on the result: the eleven tests pass. Two browser tests failed, `ScriptFixtureTests.The_browser_is_shared_by_tests_and_goes_with_its_profile_when_the_fixture_does`
and `DetailScriptTests.Back_returns_the_focus_and_the_scroll_of_each_selection_left`. Run alone, both passed three times of three.
Neither is marked `flaky` yet, and the first asks for a process to be gone the moment it is stopped.

What SAL-TK-712's review left open: a few seconds between `salon task` starting and its log being written, in which a dead
server's start could be made twice; and no test of Start now or Drop wait after a dead claim.

## Later on 23 December

- **SAL-PL-61d:** the baseline was committed at the person's word, on `sal/pl-61` at `fa9b8acc`. The step was not ticked. The plan's
  owner was asked whether the compression note is worth building, and proposed change 2, which drops SAL-PL-61e, SAL-PL-61f and SAL-PL-61h.
- **SAL-PL-67f:** `dotnet-counters` was installed at the person's word. Readings of the installed server, build `765535bd7358`,
  process 41988, started 12:31:21. The counters are the last of a minute's reading.

| Reading | Generation 2 | Committed | Working set |
|---|---|---|---|
| after 10 minutes, 12:41 to 12:42 | 239.2 MB | 410.3 MB | 555.8 MB |
- **SAL-PL-61, change 2** was approved and SAL-PL-61d marked done, both at the person's word.
- **SAL-PL-61p.2:** SAL-TK-721 stopped because no task has git. The history and logs were read by hand and given to the plan's owner: no
  commit in the window touches how a step reads; attempts of the same size make about half the calls; Claude Code went from 2.1.353 to 2.1.354
  in the gap. Likely, not proven. Friction: change 2 gave a task work that needs git, which no task has.
- A task to record the provider's version with each attempt was started at the person's word; it stops at their gate.
- **SAL-PL-61, gate g** was approved at the person's word.
- **SAL-TK-722** was approved at the person's word. A real session was seen to report its version in `claude_code_version`.
- **SAL-PL-61, gate k** was approved at the person's word, and SAL-PL-66's owner was asked whether SAL-PL-66b must wait for SAL-PL-60g: SAL-PL-61m needs 20 tasks, and the active plans could supply one.

## Install of `122afc55`, evening of 23 December

- The process tier was run on a clean copy of `122afc55`: 763 of 764 passed.
  `DetailScriptTests.Back_returns_the_focus_and_the_scroll_of_each_selection_left` failed, and then failed 3 runs of 9 alone, so the
  busy machine blamed for it above is not the cause. The page and the test are the same in build `765535bd7358`. With two frames waited
  before its press of Back it passed 12 of 12: likely a late scroll event filed under the wrong selection. A task to mend the page was started.
- At the person's word `122afc55` was installed over that failure, the server restarted at 18:46:54 as process 88336, and change 1 on
  SAL-PL-66 approved, so SAL-PL-66b waits on SAL-PL-66a alone.
- The eight-hour reading of process 41988 was given up for this. The three readings of SAL-PL-67f start again on `122afc55`.

Friction: in the main checkout every test host dies at its start with "Win32Exception (5): Access is denied", where it opens the
`dotnet` process that started it. The same tests run in a scratch copy. The cause is not known.
- **SAL-TK-724** passed its checks and review. Neither agent could run the new test on the old script, so it was done by hand: with the
  old `detail.js` the new test failed 4 runs of 4; with the new one all five `DetailScriptTests` passed 12 runs of 12.
  The person approved it, and it is on `main` at `87386ec3`. It is not in the installed build.
- **SAL-PL-67f**, first reading of build `122afc55`, process 88336, 18:57 to 18:58, with SAL-PL-66b under way: generation 2 262.3 MB,
  committed 471.4 MB, working set 623.9 MB.
- **Two new plans** were asked for at the person's word, from reviewers' open follow-ups: SAL-TK-728 drafts SAL-PL-68 (a waiting proposal starts one
  task, and its buttons) and SAL-TK-729 drafts one on reading task logs and the length of a refresh. Both asked a question, and the person chose option a
  of each: an unknown event is skipped only where it is marked safe to skip, which no event that a budget or a decision reads may be; and a
  proposal stays claimed while the process that starts its task lives.

Friction: the list of follow-ups given to the person held one that `main` had already mended. A finding says nothing of whether it was mended since.

## Where a refresh of the server spends its time, 23 December

Measured on `122afc55` in a scratch copy, with a feed of its own over the two listed repositories, read only, while tasks ran.

- Refreshes 2 to 6 of one run took 7.8 to 10.4 s, one of them with nothing changed. In a second run, with git's own trace on and the machine
  busier, refreshes 2 to 5 took 12.8 to 14.6 s. The first of each run took 32 s and 47 s.
- Reading logs and building views took under 0.02 s of each. `Resolves` took 3.1 to 4.6 s in the first run, `Unapproved` about 0.4 s, and the
  rest is in no phase that `RefreshTimes` counts.
- The last refresh of the second run started 205 git processes, one after another: 102 `rev-parse` of plans' branches, 32 `rev-parse` of a commit,
  and the rest mostly `ls-tree` and `cat-file` of the same few plan documents, one of them read 12 times.
- The installed server took 7.6 and 7.7 s to answer for SAL-TK-724 in two tries of three, and under 0.05 s for the list.
- **SAL-PL-66, gate h** was approved at the person's word. Follow-up left: `PlanSummary.cs` names only the first check of a full run.
- **SAL-PL-66** landed on `main` at `a492ed2e`. **SAL-PL-68** and **SAL-PL-70** were approved by the person.
- **SAL-TK-737** rewrites SAL-PL-69 around the measured git calls. It was sent back once at the person's word, to undo an edit to SAL-PL-70, whose
  document is ticked on its own branch: a trial merge conflicted. **SAL-TK-738** drafts a plan on waits between plans. The person chose: a wait
  written only as prose is refused, with no new mark (a simple rule caught 3 of 603 steps, 1 of them true); each step lists its files; and a step
  may wait on a plan still being drafted, which holds the step and not the approval.
- **SAL-TK-740**, on models' effort: the person took the planner's three picks.

Friction: a `plan` task that rewrites one plan may edit another that is approved and under way, and its checks and review pass it.
- **SAL-PL-68, change 1** was approved at the person's word: SAL-PL-68f keeps a proposal claimed where its start timed out and the child still runs.
- **SAL-PL-69** was approved at the person's word as SAL-TK-737 rewrote it. **SAL-TK-740** was sent back with the effort levels both programs take, xhigh
  among them, which were looked up by hand. **SAL-TK-738**: the plan check refuses only new plan documents with no address.

Friction: SAL-PL-73 told steps to read a program's `--help`, which no step's agent can run; the plan's review passed it.
- At the person's word: **SAL-PL-70, change 1** was approved, which adds `PlanDoing.cs` to its territory, and SAL-TK-745 retried; SAL-TK-738 and
  SAL-TK-740 were approved, and then their plans, **SAL-PL-71** (waits between plans) and **SAL-PL-73** (model effort).

Friction: the retry of SAL-TK-745 could not work, since a task keeps the territory it started with (SAL-CN-8). The plan's owner, the Desk and the
agent doing this work all recommended it. Nothing at the escalation says so, and the task's note told it the territory had changed.

Friction: SAL-TK-740's merge met git's `index.lock` for a moment and was held until `salon merge` was run by hand; salon did not try it again.
- At the person's word: SAL-TK-745 and SAL-TK-748 were declined, **SAL-PL-68, change 2** was approved, which adds `Conversation.cs` to its territory, and
  new tasks took the steps with the first tasks' findings in their briefs: SAL-TK-751 for SAL-PL-70d and SAL-TK-752 for SAL-PL-68c.
- At the person's word, two follow-up steps found by reviews were approved: **SAL-PL-68, change 3** (SAL-PL-68g, a kept claim is always released) and
  **SAL-PL-69, change 1** (SAL-PL-69d, a skipped event keeps its number).
- **SAL-PL-68, change 4** was declined at the person's word with a note: as written, a draft whose send failed would stay claimed by the server until
  it restarted, since the next send settles a claim only once its claimer has ended. The owner is to propose the step again.
- **SAL-PL-68, change 5** was approved at the person's word: SAL-PL-68h, as the note on change 4 asked.
- **SAL-TK-739** (SAL-PL-72, the Desk's panel) was sent back at the person's word: its Status tab gave counts, and is to list the running, paused and
  stalled tasks.
- **SAL-PL-70, change 2** was approved at the person's word: SAL-PL-70f mends two mock scenes that show the wrong sign. No one has seen the new sign
  drawn; it is to be looked at in light and dark before gate e.
- **SAL-TK-758** (tasks take their plan's changed territory): the person answered its four questions. Once its plan is approved, SAL-PL-73's owner is to
  be asked for a change that has SAL-PL-73b wait on it.
- At the person's word: SAL-TK-758 and **SAL-PL-74** (tasks take their plan's current territory) were approved, and SAL-PL-73's owner was asked to have
  SAL-PL-73b wait on SAL-PL-74a. **SAL-PL-68, gate e** was approved. A small task is to mend a gap in `DraftSends.Release` once it has landed.
- **SAL-PL-72** and SAL-TK-759's words were settled by the person on the page.
- **SAL-PL-68** landed at `4a80cae4`; SAL-TK-762 mends the gap in `DraftSends.Release`. Its process tier has not been run.
- SAL-PL-70 looked at on `26bf9a59` in made-up scenes: `landing-refused` shows the "Waiting on you" sign in light and dark, `quiet-plans` two bars for a
  failed check, and the plane opens with its marks in view, with a plan selected and with none.
- **SAL-PL-75** (the Desk is warned where a reply offers no act) was approved at the person's word. SAL-PL-73b now waits on SAL-PL-74a.
- At the person's word: **SAL-PL-70** landed at `08850d40`, its last gate, and **SAL-TK-762** merged at `5e4a5fbe`. Neither is installed. The process
  tier has not been run since `122afc55`, and is owed before the next install for SAL-TK-724, SAL-PL-66, SAL-PL-68 and SAL-PL-70.
- At the person's word: change 1 on **SAL-PL-71** approved, which adds SAL-PL-71g (the page reads drafts too), and **SAL-TK-765** sent back once: it drew
  dropped steps apart inside a plan, and not in the ring round a plan's mark or the panel's row of letters.
- Friction: the person's note on dropped steps named both the plan view and the parent view. The Desk's brief kept only the first, and the task's
  review, which reads the brief, could not find the loss.
- **SAL-PL-74** landed at `3ac2ec45`, its last gate: the person answered its choice (SAL-PL-74c, a: every move takes the current territory) and
  approved it. Not installed; the process tier is owed for it too. Left over: `salon explain` names `TerritoryTaken` as the source of a retried
  step's plan and Specialist, which still come from `TaskStarted`.
- Friction: I recommended that gate without telling the person it held a choice, and the approval was refused. A gate's choices are to be read first.
- At the person's word: **SAL-TK-765** merged at `bbff0279`: dropped steps read as dropped in a plan, in the ring round its mark and in its panel. Not installed.
- At the person's word: **SAL-PL-69** landed at `3b5e9a07`, its last gate. I ran its real-git tests at `aa447cdf` first (31 passed). Not
  installed. Owed after the install: the refresh's time and its count of git processes, against 7.8 to 14.6 s and 205 before.
- At the person's word: change 2 on **SAL-PL-71** declined, to be proposed again with SAL-PL-71j after SAL-PL-71h and with budget for both.
- Friction: a plan's owner proposed two steps that rest on the same method, in no order, on the plan whose own step finds such pairs. The change
  also added steps and no budget, and nothing said so to the person.
- At the person's word: change 3 on **SAL-PL-71** approved: SAL-PL-71h, then SAL-PL-71j, both before gate f, with 650,000 weighted tokens more.
- At the person's word: change 2 on **SAL-PL-73** approved: SAL-PL-73j, eval results keep the effort they ran at, before gate g.
- At the person's word: change 4 on **SAL-PL-71** approved: SAL-PL-71j also words the reason in the plan's summary and in cited plan logs.
- At the person's word: change 3 on **SAL-PL-73** approved (SAL-PL-73k: person reviews and a refused pin by effort), and its owner asked that the heading of each group of reviews name the effort too.
- SAL-PL-67f, second reading, `122afc55`, process 88336 after eight hours (02:48 on 24 December), last of 60 samples: generation 2 1,149.9 MB, large
  objects 467.3 MB (264.3 at the first sample), committed 1,855.3 MB, working set 1,959.4 MB. At ten minutes: 262.3, 123.4, 471.4 and 623.9 MB. No
  generation 2 collection ran in the minute read, so how much of it is still held and how much is only not yet collected is not known.
- Process tier on a clean copy of `bfe95cba` (sal/pl-71, which holds all of `main`'s code of 02:50): 778 of 778 passed. It covers what has landed
  since `122afc55`, SAL-PL-71 included.
- **SAL-PL-72** gate j looked at on `8dc92e44` in made-up scenes: `busy-desk` (Status, Notes, Commits; light, dark, 640 px), `questions`, `swarm`. The tabs
  fit on one line and what waits on the person stays above them. A folded item's question shows in `questions`, which the plan's owner said no scene had.
  Not seen: the "and N more" foldout. Left over: "Waiting on you" writes a plan's address as plain text, with no badge, and centres a title that wraps.
  It merges cleanly with `main`, sal/pl-71 and sal/pl-73. The process tier's run of `bfe95cba` does not cover it, so the tier is owed again before an install.
- At the person's word (24 December, 07:33): **SAL-PL-71** landed at `e961c153`, its last gate; **SAL-PL-72** gate j approved, landing once its checks pass on
  what `main` now holds; change 4 on **SAL-PL-73** approved; **SAL-TK-787** started, which holds a change's steps to the rules of order and shared files.
- **The memory growth is a leak, and its cause is found.** `dotnet-gcdump` on process 88336: 1,060 MB still held after a full collection, 810 MB of it in
  `PlanBranches._incoming` (`src/Salon.Engine/PlanHolds.cs`), which keeps a list of changed paths for each pair of plan tip and `main` commit and drops
  none. `PlanScheduler.Ready` asks it for every approved plan, finished ones too, at each move of `main`; there are 71 plan branches, and each new pair
  costs a merge in git. Nothing landed since `122afc55` changes this. The snapshot is `salon-88336.gcdump` in the session's scratchpad.
- At the person's word: a reviewed task started to fix that leak (brief: keep only answers that can be asked for again, and compare no finished plan). The install waits for it.
- **SAL-PL-72** landed at `de2f7977`, its last gate. Not installed.
- **SAL-TK-786** (a plan's icon) read at its gate at `15b8981c`: it does what was asked, and conflicts with SAL-PL-72 in `WorldColumn.razor`, in the
  Desk's lists of waiting and active plans, where SAL-PL-72 split a plan's address from its title.
- **SAL-PL-73** gate g read at `945ea2bd`: merges cleanly, no choices. `claude --help` (2.1.357) lists the five levels. Codex's documentation has the key
  `model_reasoning_effort`, with levels to `xhigh`; `max` on Codex is not proven, and Codex is not on this machine's path.
- **SAL-TK-789** (the leak) read at its gate at `1e19aa73`. Its two tests pass, and with the two mends switched off both fail (5 answers kept for 1, 3 for 0).
  Plans that ended with no gate landed are still compared at each move of `main`, but no longer add up. No test holds that a finished plan given new steps is picked up.
- **SAL-TK-787** read at its gate at `5598cedf`. Left over: SAL-CN-7 still says an approved plan's steps are never held to the two rules; the task could not write there.
- Friction: a task's brief of mine named a rule and not the concept that states it, so the concept fell outside what the task might write.
- At the person's word (24 December): **SAL-TK-789** and **SAL-TK-787** approved and merged; **SAL-PL-73** gate g approved, landing once its checks pass on
  what `main` now holds; **SAL-TK-786** approved, its author resolving the conflict. A small documentation task for SAL-CN-7 starts once SAL-TK-786 has merged.
- **SAL-TK-786** merged and **SAL-PL-73** landed gate g (24 December). The icon looked at in `busy-desk` on `10ef5a85`, with an icon given to the made-up plans in
  a throwaway copy: it is before the title on the plane, in the list and in the Desk's lists. A plan's mark on the plane keeps its document sign, where a task's shows its emoji.
- Process tier on a clean copy of `10ef5a85`, which holds all of `main`'s code: 780 of 780 passed, in 2 minutes 14 seconds.
- Friction: SAL-TK-790, the documentation task, was started as `direct`, whose author may write only `src/**` and `tests/**`, so it stopped at once. No built-in
  workflow of one author may write documentation. Declined and started again from a workflow file that may write SAL-CN-7 alone.
- **SAL-PL-75** change 1 read: it adds `src/Salon.Core/Events.cs` to the territory and nothing else. SAL-PL-75a names that file as where its two new events are
  registered, and the plan's `Territory:` line left it out, so SAL-TK-791 escalated. To recommend, then a retry of SAL-TK-791.
- At the person's word (24 December): **SAL-TK-792** merged; change 1 on **SAL-PL-75** approved; `f9f25635` installed and the server restarted at 11:05:37 as
  process 96496 (the old one held 1,969 MB); SAL-TK-791 retried with the wider territory.

## A refresh of the server after SAL-PL-66 and SAL-PL-70, 24 December

Measured on `f9f25635` as on 23 December, with a task running.

- Refreshes 2 to 6 took 0.8 to 1.3 s in one run and 0.8 to 1.4 s with git's trace on, for 7.8 to 14.6 s before. The first took 23 and 29 s, for 32 and 47 s.
- The last refresh started 10 git processes, for 205 before. In nearly all of these refreshes nothing had changed; a refresh after `main` moves was not timed.
- The installed server answered for SAL-TK-724 in under 0.1 s, for over 7 s before.
- SAL-PL-67f, `f9f25635`, process 96496 at ten minutes (last of 60 samples, a task running and two measuring runs just before): generation 2 281.4 MB, large
  objects 153.2 MB, committed 543.6 MB, working set 692.7 MB. This is close to the ten-minute reading of `122afc55`, as expected: the leak shows only with hours.
- **SAL-PL-75** gate d read at `ee74e324`, its only gate: SAL-PL-75a, b and c are done, landing build and test pass, no choices, merges cleanly. The warning has the
  words of question 234; a follow-up turn is never followed by another. The marks "No action needed" and "No action offered" looked at in `escalation-chat`
  (light, 640 px): they sit under the reply, small and quiet. Not seen: the tip with the Desk's reason. Not proven: that the real Desk heeds the warning.
  A Desk that settles a matter with its own tool, such as adding budget, is warned too, and costs one more turn.
- At the person's word (24 December): **SAL-PL-75** landed at `7f641954`, its last gate; not installed. **SAL-PL-57j** marked done with the run's result.
- At the person's word: **SAL-TK-795** started (24 December, 11:53): the Desk's "Waiting on you" row, a plan's icon in its square, the reason behind "No action needed".

## Why an agent's actions float in a conversation, 24 December

The person: "Let's also consider how we could make actions embed more naturally in conversations with agents. Currently they can be a little floating at the
top and contextless from their original invokation". Read from the code and the real logs; nothing is changed.

- `layout.md` says open items stand first, above the messages, and `ConversationView.razor` draws them so, with drafts above those. An item goes to its place
  in time only once answered.
- An item holds no link to the turn or the reply it came from. An escalation's item is made from the plan's log, set after all that was said, and its time is when
  the server first saw it, so a restart gives it a new one (`EscalationWidgets.Items`).
- In the conversations of the two Desks and the one Specialist, 137 of 217 turns made a proposal, a choice or an escalation. Every one of the 137 also ended in words, said
  after the act was recorded, and 42 made more than one. So each act has a reply it belongs to.
- SAL-PL-75 records why salon gave a turn (`TurnStarted.Cause`), which can say what a reply answers.
- At the person's word: a planning task started for actions beside the message that prompted them, in a column that extends the bar's panel to the right. The
  person's design; narrow windows are left out of it: "dealing with responsive layout is a future task in and of itself".
- **SAL-TK-795** read at its gate at `92e6b0a0` and looked at in `busy-desk` and `escalation-chat`: badges in "Waiting on you", titles to the left, a plan's icon in its
  square and out of its name, and the Desk's reason shown when Tab reaches "No action needed". Long press not tried. Merges cleanly.
- **SAL-TK-796** (SAL-PL-76, actions beside their messages) read at its gate. Two faults the review missed: gate f would change real conversations before their actions have a
  place, and SAL-PL-76g would give owners and Specialists a cause, so that the Desk's warning would be said to them. To recommend sending it back with a note.
- At the person's word: **SAL-TK-795** approved; **SAL-TK-796** sent back to its author with the note on both faults.
- **SAL-TK-796** read again at `d68058eb`: both faults mended; a real conversation takes the new arrangement only once every item of it has a place. To recommend.
- At the person's word (24 December): **SAL-TK-796** merged and **SAL-PL-76** approved with 3,300,000 weighted tokens.
- **SAL-TK-802** (the Desk's task: board posts read like email) read at its gate at `567ac986` and looked at in the scene `concept`, light and dark: the From, To and
  Subject header and the "Expired" heading are as asked. A post and its expiry show a clock time and no day, as before the task, though posts last for days. At the
  person's word, sent back to show the day and to wrap one long line of `page.md`.
- **SAL-TK-802** read again at `ae1f117e`: the day and time stand on each post and its expiry, with a test; the manual line is wrapped. To recommend.
- **SAL-PL-76f** looked at before its gate opened, at `263f5bb9`, scene `actions`, 1500 and 1000 px. The lane, the markers, compact actions, "Details" and the focus after an
  answer work, and a narrow window keeps today's arrangement. To mend: a message scrolls out of sight while its own taller actions are still in view, so they stand beside
  nothing (tried with `position: sticky` on the message's cell, which keeps it); each action repeats the agent's name and time above a card that names the agent;
  a choice's buttons stack one a line and "Details" fills the card's width. In the made-up world "Approve" on a proposal is refused with "Choose an option or say
  something, not both", because the page sends the description with it; `main` has the same.
- At the person's word (24 December): **SAL-TK-802** merged, not installed; **SAL-PL-76** sent back at gate f with the three points above, and a request to show that the
  tests of arriving messages fail without `keepPlace`.
- **SAL-PL-76f** shown again after SAL-TK-803 and looked at, at `e8fb7bdb`: a message stays beside its actions, names are said once, short choices stand side by side. Two
  things the mend made worse: a question's reply box is at half the card's width with "Details" beside it, and a message taller than the window less 14rem scrolls inside
  itself (by an estimate from the real logs, 145 of 3,822 messages at 900 px high and 415 at 700). To recommend: approve, and mend both in a task of its own.
- At the person's word (24 December): **SAL-PL-76f** landed, `main` at `94fd9c89`, not installed. **SAL-TK-804** started from `main` for the reply box and long messages.
- **SAL-PL-67f**, `f9f25635`, process 96496 after 3 h 50 min (14:55 on 24 December), one minute's reading cut to 20 seconds: generation 2 296.2 MB, large objects 146.4 MB,
  committed 537.8 MB, working set 600.7 MB. Since ten minutes: generation 2 up 14.8 MB in 3 h 39 min, about 4 MB an hour, and the other three down. `122afc55` grew by about
  115 MB an hour. The person asked what would be lost by not waiting for eight hours.
- At the person's word, the eight-hour reading was dropped for the one at 3 h 50 min.
- **Process tier on `f0b85a21`**, before an install, with two tasks running: 786 of 787 passed. `HeadlessBrowserTests.A_disposed_browser_leaves_no_profile` failed: the
  browser's profile folder was left. `HeadlessBrowser.DiscardAsync` tries five times, 200 ms apart, then gives up without a word, and a busy machine holds the files longer.
  The class passed three times alone, and all 387 process tests of `Salon.Engine.Tests` passed on a second run. The code is unchanged since the installed build. The person had
  been told the install would stop if any test failed, so it waits for their word.
- **SAL-TK-804** read at its gate at `65c2ab2b` and looked at in the scene `actions` at 900 and 700 high: the reply box has the card's width with "Details" and "Reply" beneath, and
  no message has a scroll of its own. With a lane made taller by hand, a long message stays with its end at the foot of the list, which the reviewer had not seen. Tab
  reaches "Reply" before "Details", the other way round from how they stand. To recommend.
- **SAL-PL-76m** read and looked at, at `929abb11`, on copies of the real logs: a scratch build of the branch with the commands, the plan runner and the Desk's wake left out, a data
  folder of its own, and the Desk's log cut at its busiest moment (23 December, 22:37, five open). Each proposal stands beside the Desk's message about it; two plan owners' and the
  Desk's conversations open without an error. The plan has used 3,026,780 of 3,300,000 weighted tokens, and nothing is left in it but the gate.
- **A fault I missed at SAL-PL-76f:** `watchLane` in `chat.js` learns where an action is only from an `IntersectionObserver`, which says nothing when an action goes from
  below to above without being seen between. So a jump ("Newest", End, the scroll bar) leaves the markers wrong until it is passed slowly: "1 above" at the very top,
  "1 below" at the very bottom. To recommend: approve SAL-PL-76m, and mend it in SAL-TK-804, which changes the same file, before an install.
- At the person's word (24 December): **SAL-PL-76m** approved; **SAL-TK-804** sent back for the markers and the order of "Reply" and "Details". The install and the last reading of
  SAL-PL-67f wait for it, so that one install brings all.
- **SAL-TK-804** read again at its gate, merged by hand with `main` at `50d383c2` (tree `9a9d5f30`): the markers are right after every jump in the scene `actions`, up and down, and
  "Reply" stands before "Details". The author had not run the new test without the mend: with `chat.js` of `65c2ab2b` it fails, waiting for 3 above and 0 below. The process
  tier on that merge: 789 of 789. To recommend: merge, install, and the last reading of SAL-PL-67f.
- At the person's word (24 December): **SAL-TK-804** merged (`80255b9c`); that commit installed, its code the same as tested; the server restarted twice.
- **SAL-PL-67f, the two collectors on one build**, `80255b9c`, each ten minutes after a start with no task running, means over a minute: Workstation (`DOTNET_gcServer=0`,
  process 144680, 24 threads): generation 2 288.9 MB, large objects 199.7, committed 524.3, working set 662.4, paused 0.87% of the time. Server (process 124608, 56 threads):
  generation 2 249.8 MB, large objects 124.8, committed 490.1, working set 630.4, paused 0.37%. Processor time alike. To recommend: Server, as now.
- At the person's word (24 December): **SAL-PL-67f** marked done with every reading; **SAL-PL-67g** answered b, Server.
- **SAL-TK-810** (SAL-PL-67h) escalated: neither the task nor the plan's owner nor the Desk could see the note given with `salon plan done SAL-PL-67f`, which held the readings. Retried
  with the figures as its note. The escalation and the Desk's draft stood beside the Desk's message on the real page, the first real use of the actions lane.
- **A freeze in the installed build `80255b9c`, brought in by SAL-TK-804 and missed by me.** With a long conversation (893 rows) and one pending action, at 1100 px or more, opening
  the panel stops the page for at least 25 seconds. `stickMessages` reads a height and writes a style by turns for each message, so the whole list is laid out again each time.
  Reading all, then writing, opened it in under 0.7 seconds on the same log. SAL-PL-76 had been tried on the real logs, but before SAL-TK-804 was merged; SAL-TK-804 only on the
  made-up scene of about 20 messages. It also explains a "2 below" on the real Desk with both actions in view.
- At the person's word (24 December): **SAL-TK-811** started, for the freeze.
- **SAL-PL-67l** read at `c07accc0` and looked at in the scene `queue`. SAL-TK-809 kept both sides of the merge: `main`'s shared folder and the plan's step name and callbacks.
  The waits, the branch check's name and the manual's figures are as asked. The meter that holds the line is drawn in the failure red, against "A wait for the machine is not
  a failure" in `page.md`. To recommend: answer SAL-PL-67m b, and send the gate back for the colour and the scene's `SAL-PL-3`, which should be a `DEM-PL` address.
- At the person's word (24 December): the gate's choice on the meter's colour answered b, and **SAL-PL-67l** sent back for the colour and the scene's plan address.
- **SAL-TK-811** escalated at its loop limit: its new test passes with the old `size` too (seen by me as well, twice), so it holds nothing. The mend itself, merged with `main` in a
  scratch copy and opened on the Desk's real log (854 rows, five open actions), showed the panel at once with the markers right after every jump.
- The freeze made on a made-up page: with the page's real `salon.css`, the real nesting of the bar's panel and a 1500 px window, 900 rows of two short paragraphs took the old script
  38 seconds and the new one 0.16. The author's page had copied only some of the rules. Gate SAL-PL-67l came back at `2a2d1698` with both changes made.
- At the person's word (24 December): **SAL-PL-67l** approved, and **SAL-TK-811** retried with a note saying how to build the page that freezes.
- **SAL-PL-67** landed, `7f05f52e`. **SAL-TK-811** escalated again: on the page made as my note said, its test still passed with the old script. My note was wrong about the cause. The
  freeze needs a scrollbar that takes up width, and salon's test browser is started with `--hide-scrollbars` (`HeadlessBrowser.cs:158`); my own browser was not. Without that flag, in
  a scratch merge with `main`: the old script fails the test at its 10 seconds, the new one passes in 0.7, and all 281 tests that use the browser pass.
- At the person's word (24 December): **SAL-TK-811** retried, to start the test browser without `--hide-scrollbars`.
- **SAL-TK-811** passed its review, its test seen to fail with the old script. The process tier on it merged with `main` (`7f05f52e`): 789 of 790. The one,
  `ResourceQueueTests.A_waiter_is_told_its_place_…`, fails every time: SAL-PL-67j added what a waiter lacks to its place and mended the like test in `ToolQueueTests`, not this one. With
  its expectation mended in a scratch copy, it passes. SAL-PL-67 landed so because no check of a landing runs the process tier, and I recommended approving gate l without having run it.
- At the person's word (24 December): **SAL-TK-811** merged, `e6b97f65`; that build installed and the server restarted on it (process 153440). A `direct` task started to mend the
  expectation of the one failing process test.
- At the person's word (24 December): **SAL-TK-813** merged, the mended expectation; both queue test classes pass on it, 51 of 51.
- At the person's word (24 December): **SAL-PL-77** landed (`f4924aa4`), build `1015df95a5b7` installed and the server restarted on it, the process tier added to `salon.json` as an
  advisory check of landings, and SAL-PL-77j and SAL-PL-78a marked done. **SAL-PL-78**, **79**, **80** and **81** approved, change 1 of SAL-PL-78 too. The process tier on that build: 789 of 790.
  `PlanRunnerTests.The_server_starts_a_ready_step_once_…` found no landing (line 125) once, with seven projects running together; it passed five times alone and once with its suite.
  The cause is not known.
- At the person's word (25 December): one Codex task run in a throwaway repository, `gpt-6.2-sol` at low and `gpt-6.1-sol` at high, to its gate; **SAL-PL-59m** and **SAL-PL-73h** marked done and
  both plans finished. Codex was there all along, inside the desktop app and not on the path; I had said twice that it needed installing without looking for it.
- 390,000 tokens added to **SAL-TK-829** and 1,200,000 to **SAL-PL-78**, whose owner had used about 500,000 against an expected 198,000.
- At the person's word (25 December): `"running": 6` set in `salon.json` (`bc09962b`), and a `reviewed` task started to measure what a `look` takes.
- At the person's word (25 December): 1,500,000 tokens added to **SAL-PL-80** and 400,000 to **SAL-TK-830**; **SAL-TK-833** answered a; a `reviewed` task started on the owners' reading.
- The person slept from about 04:10 on 25 December and asked for the work to go on where the course is clear. At the person's word before that: change 1 of **SAL-PL-80** with 1,500,000 tokens, 300,000 to **SAL-TK-836**, **SAL-TK-833** merged, **SAL-PL-82** approved, **SAL-TK-837** merged and installed.
- Under that word: 1,000,000 tokens to **SAL-PL-82** and 300,000 to **SAL-TK-841**, which stopped after a review with three things to fix. The person had been told to expect near 2 million for the plan.
- **SAL-TK-838** merged after a comparison on Opus 5.6 at medium. Old wording: 9 of 10 passed, 280,444 weighted tokens. New wording: 10 of 10, 252,522. The cap of 500,000 for both was passed by 32,966, as repeats already begun are finished. The case of a line made untrue ran once with each wording and passed both times. The owners of the small example read about the same with either wording, so a saving is not shown. It is to be looked for in the first briefs of real steps, against 13 to 39 files read before.
- While the person slept, 25 December, approved under their word: change 1 of **SAL-PL-79** (the wait on SAL-PL-82d that they had asked for), change 1 of **SAL-PL-82** (a file missing from SAL-PL-82b), change 2 of **SAL-PL-81** (SAL-PL-81n: a proposal's rights in sight again), change 2 of **SAL-PL-80** (files of a refused or failed call). Added: 300,000 to **SAL-TK-842**, 500,000 to **SAL-PL-82**, 500,000 to **SAL-PL-81**. Left for them: **SAL-TK-836**, over its budget a second time with one review finding to fix.
- Later the same night: change 3 of **SAL-PL-81** approved (SAL-PL-81p, three faults of SAL-PL-81d). Added: 300,000 to **SAL-PL-82** and 250,000 to **SAL-TK-845**, and 300,000 to **SAL-PL-80**, enough for the step under way and not for SAL-PL-80f. Every step of the night's four plans that was reviewed cost about twice its estimate or more.
- By 06:10 on 25 December: every step before gate f of **SAL-PL-81** and gate d of **SAL-PL-82** is merged into its plan's branch, and both landings are being checked. Left for the person: change 3 of **SAL-PL-80**, which reverses a rule the plan had decided and makes SAL-PL-80f large, and about 800,000 tokens for it.
- Gate d of **SAL-PL-82** opened at 06:16 on 25 December and is left for the person. I looked at its five scenes, dark, mostly at 390 pixels and four columns at 1280: each column I opened fits and shows its acts, banner and tabs. I pressed only the Listeners tab and Add listener.
- Friction: the `process` check of a landing runs for an hour or more, or is stopped at its limit, because `LauncherTests.A_version_that_cannot_be_started_is_reported_in_one_line` puts a broken program in place and Windows opens an "Unsupported 16-Bit Application" box, which waits for a click. Three were open at 06:40, from 05:36, 05:57 and 06:16. The same suite takes minutes when I start it from my own shell, probably because the setting that keeps the box away is inherited from it; I have not tested that. A person whose installed version is damaged would meet the same box before the launcher's own message. No fix is begun.
- Gate f of **SAL-PL-81** opened by 06:58 on 25 December, its `process` check stopped at its limit in the same way, and is left for the person. I looked at the scene `actions` for the Desk and for the owner of DEM-PL-2, at 1400 and 390 pixels, dark, and pressed no answer. At 390 the markers "N above" and "N below" cover part of "Approve" and "Decline" at some places in the list; the owner means to mend it in a step after the gate.
- The process tests of `Salon.Host.Tests`, which neither landing finished, run by me on both plans' branches: 234 of 234 on each, in 45 seconds. Nothing was under way in salon from then on: every plan waited for the person or for another plan.
- At the person's word (25 December, morning): gate f of **SAL-PL-81** approved and landed (`60b7db1c`); gate d of **SAL-PL-82** approved, its checks run again as `main` had moved; change 3 of **SAL-PL-80** approved with 800,000 tokens; 300,000 added to **SAL-TK-836**; **SAL-TK-850** started, to keep the launcher from opening the Windows box.
- At the person's word (25 December): **SAL-TK-850** merged (`617af8e6`), change 2 of **SAL-PL-79** and change 4 of **SAL-PL-81** approved, 1,500,000 tokens added to **SAL-PL-81**, and a planning task started on what owners and the Desk spend after long breaks. **SAL-PL-82** landed (`9e105ada`).
- The Windows box was confirmed as the cause: with the fix taken out, the launcher's test fails at its 30 seconds; with it, all 60 pass in 10. The launcher already installed is from November and is not replaced by `salon install`: `salon/bin` has to be removed first.
- The process tier on `main` at `87afad7a` (SAL-PL-81's gate f, SAL-PL-82, SAL-TK-838, SAL-TK-850), run while salon tested two plans: 780 of 793. The 13 were all browser tests of the engine, most of them because the browser still held a file of its profile when the test deleted the folder. Those three classes again by themselves, salon still busy: 1 of 32 failed, then 4, not the same ones. The same tests failed in the same way on older builds. They want mending: they fail for a busy machine.
- At the person's word (25 December): a `reviewed` task started on the browser tests that fail when the machine is busy.
- At the person's word (25 December): **SAL-TK-853** merged (`0d292f34`) and **SAL-PL-83** approved, a new session for an owner or the Desk after a long break. The provider keeps these sessions for an hour: every cache write in the latest sessions of the Desk and of the owners of SAL-PL-80 and SAL-PL-81 is marked `ephemeral_1h`.
- At the person's word (25 December): gate e of **SAL-PL-80** approved and landed (`51ce4426`), its last. The process tier on it: 802 of 802, with the browser tests run by themselves after the rest. Build `66c2ab76a179` installed, the launcher of November replaced (`bin` moved aside, a new one built by `salon install`, the old one deleted), and the server restarted on it (process 180760). The tasks under way went on.
- The `process` check of SAL-PL-80's landing took 5 minutes 19 seconds, against 46 to 98 minutes before SAL-TK-850.
- At the person's word (25 December): **SAL-TK-855** (`ddfc7960`) and **SAL-TK-859** (`31b23d5a`) merged. SAL-TK-855 found a fault of salon's and not of the tests: a killed browser could live on for up to a minute on a busy machine. Five of SAL-TK-859's ten tests fail on the old code, which I ran.
- Friction: one task's heavy test runs made every agent's selected test runs claim the whole of the processors, as the claim is the largest of the last five. At the person's word a `reviewed` task was started to mend it. `SAL-CN-6` is to be updated by hand after it.
- Under SAL-PL-83 (25 December): SAL-PL-83b done by hand, `salon measure --turns` run and its figures committed to the branch of the plan (`7986f9fb`).
- At the person's word (25 December): change 5 of SAL-PL-81 approved and 1,500,000 tokens added to it, gate SAL-PL-83c approved (`eb8bf3e2`), SAL-TK-858 merged (`e1520367`). Friction: `plan decide` takes the plan's address, though a gate is spoken of by its step's.
- At the person's word (25 December): 1,800,000 tokens added to SAL-PL-78 and 900,000 to SAL-PL-83.

### Landings that catch up with main (25 December, after 12:15)

- The user asked how long landings spend catching up with `main`. Of 61 landings since 13 December, 22 caught up after their approval: about 12 minutes as a rule, about 6 hours in all, over 2 of them on four mended conflicts.
- At the user's word: `process` in `salon.json` was given the `ignores` of `build` and `test`, and a reviewed task was started so that an approved landing runs no advisory check, and one stopped at its limit is not run again.
- Friction: a check with no `ignores` turns off the rule that lets a landing's checks finish while `main` gains only write-ups, and nothing says so. SAL-PL-80 lost 17 minutes to it.
- Not acted on: a task merges into `main` with no fresh checks though `main` moved; taking in before steps took about 15 hours in the past week.
- SAL-TK-861 approved and merged at the user's word (`fd182222`), then the owed edits to `SAL-CN-6` and `page.md` committed. Not installed: waits for SAL-TK-864, for one restart. Owed later, with SAL-PL-78: `SAL-CN-3` on the retry of a step stopped before it ran.
- 25 December, about 13:05, at the user's word: SAL-TK-864 merged (`530a56df`) and its rules put in `SAL-CN-10`, `commands.md` and `page.md` (`0b98c2ad`); change 1 of SAL-PL-83 approved (SAL-PL-83h) and 700,000 tokens added (2,531,738 of 3,858,121). Process tier on `0b98c2ad`: 803 of 803 in 2m43s. `0b98c2adca06` installed; the server is restarted once no plan checks or lands.
- 25 December, afternoon, at the user's word: gate SAL-PL-78f approved and landed (`e49b3b83`), `SAL-CN-3` on a step stopped before it ran (`cca99219`), `cca992193424` installed, `rights.search` offered in `salon.json` (`24e258f7`), server restarted with `SALON_SEARCH_KEY`, which the user set. SAL-PL-78g, the trial, is left. A restart from a shell opened before the key was set does not have it: hand it on from the user's own variables.
- 25 December, at the user's word: choices 90 and 91 of SAL-TK-870 answered b and b; SAL-PL-78g marked done. I compared the trial's prices, allowance, reset and usage request with Tavily's pages by hand, and read all 8 queries. Friction of the trial: raw HTML, no reading of a page in parts, no snippets, query strings refused.
- 25 December, at the user's word: gate SAL-PL-81k and gate SAL-PL-83f approved and landed; 1,500,000 tokens added to SAL-PL-79 and 400,000 to SAL-PL-78; SAL-TK-870 merged and SAL-PL-84 approved. Friction: `salon answer` and `salon retry` start the task's driver from the caller's shell, so a shell without `SALON_SEARCH_KEY` stops a task that may search.
- 25 December: build 0f0a86104d53 installed and the server restarted after 806 of 806 process tests.
- 25 December, friction: a Desk's draft message to a plan's owner (NOV-PR-22) still waited on the person after the owner had named the cause and the Desk had said the message was not needed. The Desk has no tool to withdraw a draft, and a message draft is not tied to the problem it was written for. Sent to salon's Desk to propose a task.
- 25 December: SAL-PL-78 landed at gate k (a1490928), its last. Not proven: a real reviewer using read_sources. SAL-PR-47 proposed for the drafts friction.
- 25 December: SAL-PL-84 landed at gate b (6f74a71c), choice g a; 1,000,000 added to SAL-PL-79; SAL-PL-78, 80, 81, 82 moved to done; build 1675574fd8f0 installed and the server restarted. The process tier had passed on the same code at SAL-PL-84's landing.
- 25 December: SAL-PL-79 landed at gate e (42c23536) after a browser test of pairing through a local TLS proxy; 841 of 841 process tests; build 42c23536c5ac installed, server restarted. A plan for persistent implementers asked of the Desk.
- 25 December: SAL-TK-884 answered b, a, a, with the cache prices. SAL-PL-84 gate e: a scratch server with the real key showed Tavily's answer, 8 credits of 1,000, where salon had sent 18 searches by then (10 of them 25 minutes earlier): lag or uncounted, for SAL-PL-84f.
- 25 December: SAL-PL-84 gate e landed (17f80b68), SAL-TK-879 merged (36852bce), 1,500,000 weighted tokens added to SAL-PL-79 and SAL-TK-881 resumed. First tier and 841 process tests passed on 36852bce; installed.
- 25 December: SAL-TK-884 approved and merged (05a7d558). I ran the probe of SAL-PL-85a at the user's word, Claude Code 2.1.358, claude-sonnet-5-6, tools off as a step has them, slash commands off and on. A session is continued from its own folder and from another. Cache writes are kept one hour, none for five minutes. With `--disable-slash-commands`, `/compact` answers "/compact isn't available in this environment." with exit 0 and compresses nothing. Without it, `/compact <words>` works headless: `compact_boundary`, trigger `manual`, 5,573 to 1,226 tokens, so the 100,000 floor does not hold for it. It followed the words but kept the last exchange word for word. The `usage` of its result is all zeros though the cost rose, so its tokens must be read elsewhere. The session's file is `~/.claude/projects/<folder>/<id>.jsonl`, with a folder `<id>` beside it after a compression.
  The tokens of a compression are in `modelUsage` of its result, which adds up over the whole session, so what one compression used is the difference from the run before. The compression wrote its own cache for five minutes.
- 25 December: SAL-PL-85 approved with 7,000,000; its owner put the probe's findings into SAL-PL-85g and SAL-PL-85k by change 1, approved, and SAL-PL-85a marked done.
- 25 December: SAL-PL-85 gate d reviewed. Its `salon measure --attempts`, run on this repository's real logs, took 3 seconds: 1,298 attempts, 512 of them repeats, 490 of those within an hour of the attempt before, 19% of the implementers' weighted tokens. The implementer had no event logs in its worktree to try it on.
- 25 December: SAL-TK-890 (readable fetch) tried on ten real pages: Claude Code's prompt caching page came as 47,402 characters in 3 parts, where such pages were kept as 377,000 to 472,000 before; a PDF was refused; no markup was left over but in one page about HTML. Two pages were refused for causes older than the task: learn.microsoft.com redirects to an address with a query string, and Wikipedia answers 403, probably because fetch sends no User-Agent.
- 25 December: SAL-PL-85 gate d (828dc7f9) and SAL-TK-890 (6f6257b5) merged. First tier and 845 process tests passed on 6f6257b5. The Desk was asked for a small task on fetch: User-Agent, character set, HTML5 entities, links in pre.

### 25 December, evening

- **SAL-TK-892 and SAL-TK-891 are merged and installed** (`19b07c74`, `ad8e6e4c`), at the user's word.
  One real search gave extracts on all ten results; Microsoft's page was read when found and refused when not.
- **Wikipedia refuses a request with no `User-Agent`** (403 twice) and takes `salon` (200 twice). SAL-TK-894 adds it.
- **A Specialist's retries are limited** as an owner's are: `SpecialistRoom.cs` refuses at `EscalationActs`.
  The author of SAL-TK-891 feared otherwise.
- **Three tests failed in the first run on `ad8e6e4c`**, with all test projects run at once on the machine:
  `A_server_that_was_killed_does_not_block_the_next_nor_leave_it_its_address`,
  `The_server_starts_a_ready_step_once_and_its_task_is_merged_into_the_plans_branch` and
  `The_queue_shows_the_command_that_runs_in_a_place_an_earlier_call_asked_for`. Each passed three times by itself,
  and both projects passed in full when run again. None goes through the changed code. The cause was not found;
  load is the likely one.
- **Change 2 of SAL-PL-85 is approved**: SAL-PL-85k also mends two faults the review of SAL-PL-85j found.
- **Reach is on** for the phone, by Tailscale to port 5142; an unpaired visitor saw only the pairing form. The user
  paired a phone and wrote to the Desk from it. Task icons were missing there; SAL-TK-896 mends that, not yet seen on
  the phone. The rest of SAL-PL-79f (port 5140 refused, forget and pair again) is put off at the user's word.
- **`a18e563f` is installed** (SAL-TK-894, 895, 896). Both tiers passed first time, run in groups of two to five projects.
- The user approved SAL-PR-56 (SAL-TK-897, a plan for `observed_fixes_plan.md`) and SAL-PR-57 (SAL-TK-898, five tests
  that fail under load). `ServerLock.Take` tries the lock once and trusts the owner file, which a quick restart can meet.

### Night of 27 to 28 December (the user asleep from about 00:58)

- **Landed or merged, each read by me first:** SAL-PL-97 at gate c (`dce45da32`), SAL-TK-1051 (`b32450c11`),
  SAL-TK-1056, SAL-TK-1057, SAL-TK-1058 (`68de8c68b`) and SAL-TK-1061 (`2984a2e5e`).
- **`2984a2e5e1ed` passed every tier but `live` and `flaky`:** 13,206 tests, none failed. Two slow cost tests were left
  out, `RoundCost` and `DeskListCost`. Not installed: that is the user's to approve.
- **SAL-TK-1051:** my own run of `SpecialistLookCost` gave 12 and 28 calls to git and no opens of the activations file.
  Processor time is still to be measured on the installed build.
- **SAL-PL-96:** changes 1 to 4 approved, no budget added. Gate c is left to the user, as rows were built where fans had
  been settled.
- **SAL-TK-1046** failed its fourth review on one more case of the same kind and is left stopped.
- **How a browser came to use old page files is not known.** Every build since 25 November served them the same way.
- Friction: three tests of `LostLinkTests` failed at gate SAL-PL-96c because the new layout put the Desk where they mark
  an area. No check of a task runs them, so the plan met it only at the landing, and SAL-PL-96m had to mend it.
- Friction: SAL-PL-96's owner advised merging at gate c before the result of the advisory `process` check was known.
- Friction: `page.md` conflicted twice between `main` and SAL-PL-96, and each conflict took a task to mend.
