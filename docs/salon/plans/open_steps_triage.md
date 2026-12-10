# Open steps of the plans with no address

Not a plan of work. It sorts the unticked steps of the `_plan.md` plans, so that each is
taken up or set aside. Nothing is ticked and no step is reworded.

The human, 2026-12-04, of a review of where salon needs improvement: "I think all of these
are worth doing, and through the docs task seems the best way (we can review each as it
comes through)."

Read 2026-12-04 from the code and the plans. Nothing was built or run. Verdicts:

- **Built**: the code does it.
- **Overtaken**: a plan with an address does it or replaces it.
- **Person's**: the person's to try. Marked human, done by hand, or spends tokens.
- **Wanted**: still wanted and built by no plan.
- **Not meant**: no longer meant.

"Unsure" in a row means the reading could not settle it, and it counts as not built.

`checks_that_fail_unfairly_plan.md`, `scopes_plan.md` and `stretch_goals_plan.md` have no
rows. Ticks and boxes in `done/` are left to `stretch_goals_plan.md`.

## done/adoption_plan.md

| Step | Verdict | Evidence |
|---|---|---|
| P1 | Person's | By hand on project-nova ("By hand, stage 0"); the plan records no result. Unsure whether it was run elsewhere. |
| P2 | Person's | Read-only agents over project-nova: spends tokens. No answers recorded. |
| P3 | Person's | A proposal written outside project-nova, read by a second model: spends tokens. Waits on P1, P2. |

## command_reports_plan.md

| Step | Verdict | Evidence |
|---|---|---|
| A1 | Wanted | Code built: `CommandReport.cs`, `DotnetTestReader.cs`, `DotnetBuildReader.cs`. The plan's "Differs": not tested on the recorded outputs of SAL-TK-4 and SAL-TK-5. |
| D1 | Wanted | In part: `salon.json` gives `reads` for `build`, `test` and `process`; `design.md` names the readers (about line 690). No concept or part of the manual describes reports, readers or `reads`; `manual/page.md` only lists the scene `failing-checks`. What is left is the manual, which a plan whose territory names it may write. |
| E1 | Person's | Marked human. |

## desk_and_dogfooding_plan.md

| Step | Verdict | Evidence |
|---|---|---|
| A7 | Person's | Marked human, spends. |
| B10 | Person's | Marked human, spends. |
| R1 | Wanted | Same work as `standing_texts_plan.md` 9. `reviewed.json` and `docs.json` give the review no `inputs`. |
| R2 | Wanted | Same work as `standing_texts_plan.md` 10. No "Your account last time" in `src/`. |
| R3 | Wanted | No event or list of a passing review's findings found. SAL-PL-11a shows retry notes to reviewers, not this. Has a point to settle first. |
| R4 | Wanted | A juncture to settle with the user; no code until then. Not marked human. |
| R5 | Wanted | `command-runs.json` keeps memory, processors and duration of the last five runs, for claims only. Nothing compares check times or says a check slowed. |
| R6 | Wanted | No store of tests that failed and then passed found. SAL-PL-10g runs failed checks again but lists nothing. |
| R7 | Wanted | Unsure: no record of unknown usage found in `Driver.cs`; a step stopped at its time now keeps its work (`standing_texts_plan.md` 12), which says nothing of usage. |
| R8 | Person's | Marked human. In part done: `salon.json` names readers. No `claims` (measured now, `done/resource_queue_plan.md` F) and no `limit`. The rest of `command_reports_plan.md` D1 is not in R8's wording. |
| R9 | Wanted | Unsure: the named UI tests were not read or run, and the plan records no cause. |
| R10 | Wanted | A second `docs` review is given nothing of the first. Bears on `standing_texts_plan.md` 13. |
| R11 | Built | Taken into `standing_texts_plan.md` 6, ticked: `PromptBuilder` and `Texts/step.md` say scope and time. Warnings as errors are left to `AGENTS.md` by the human's decision there. |
| R12 | Wanted | `report` by test name already takes the latest call with a report (`StepTools.cs:547`), yet refuses when none has one. Unsure of the other three: nothing found for a provider's error stream, a dead driver's event, or committing a declined summary. |
| G4 | Person's | Marked human. `salon.json` has `compressAt` 200000; the reading of the Desk's turns is not recorded. |
| H2 | Wanted | Built but for the commit's time: `CommitInfo` is `(Parents, Author, Subject)` (`Types.cs:14`). |
| H5 | Person's | Marked human, spends. |
| C1 | Person's | Marked human. |
| C2 | Wanted | `CLAUDE.md` "Process" still says the process is followed by hand "until the engine can run its own work". No workflow writes `CLAUDE.md`. |

## done/look_plan.md

| Step | Verdict | Evidence |
|---|---|---|
| 7 | Person's | Marked human, spends. |

## done/page_pass_plan.md

| Step | Verdict | Evidence |
|---|---|---|
| H1 | Wanted | Unsure: a test run, which this reading could not make. The steps it names are in `done/canvas_plan.md`; the plane has been redrawn since (`done/plane_scenes_plan.md`), so some may not exist. |

## done/plan_execution_plan.md

| Step | Verdict | Evidence |
|---|---|---|
| P4 | Wanted | The `plan` workflow writes plans (SAL-PL-5p6), but the server starts no `plan` step and nothing records the step a plan came from. |
| E6 | Wanted | Unsure: SAL-PL-2f shows on the page what has gone up. Not confirmed that it is shown where it began with each agent's words and the user's moves. |
| G1 | Overtaken | SAL-PL-1c, SAL-PL-1d. A plan beneath the step it came from is not built (see P4). |
| G2 | Overtaken | SAL-PL-2b, SAL-PL-2c; approving a plan is SAL-PL-5p8. |
| G3 | Overtaken | SAL-PL-2e. |
| G4 | Wanted | In part: scene `plans` (`Salon.Mock/Scenes.cs:487`) has steps done, running and waiting. It has no landing waiting (gates e and h are `Waiting`, none `AtGate`) and no escalation. |
| G5 | Wanted | SAL-CN-7 to SAL-CN-13 describe plans at length. Unsure of `design.md`, which was not read through. |
| G6 | Person's | Marked human, spends. |

## done/plane_plans_plan.md

| Step | Verdict | Evidence |
|---|---|---|
| 5 | Person's | Marked human. |

## plane_stable_layout_plan.md

`done/plane_scenes_plan.md` replaced the layout these steps change: `PlaneLayout.Of(world,
scope)` draws one scene at a time and nothing over anything else (`docs/salon/manual/page.md`).
It has no address, so these are "Not meant" rather than "Overtaken".

| Step | Verdict | Evidence |
|---|---|---|
| S1-B | Not meant | No `opened` argument or fan to place: one scene at a time. |
| S1-C | Not meant | A region's size for the largest fan has nothing to size. |
| S1-D | Not meant | Tests of the replaced layout. |
| S1-E | Not meant | A trial of stage 1, which is gone. |
| S1-F | Not meant | Corrects `design.md` for stage 1. Unsure that `design.md` now matches the scenes. |
| S2-B1 | Not meant | Stage 2's kept state, on the replaced layout. No slots or serials in `Plane/`. |
| S2-B1a | Not meant | As S2-B1. |
| S2-B2 | Not meant | As S2-B1. |
| S2-B3 | Not meant | As S2-B1. |
| S2-C1 | Not meant | The finished wedge of the old layout. |
| S2-C2 | Not meant | As S2-C1. |
| S2-C3 | Not meant | As S2-C1. |
| S2-E1 | Not meant | Region size from stage 2's state. |
| S2-E2 | Not meant | As S2-E1. |
| S2-E3 | Not meant | As S2-E1. |
| S2-G1 | Not meant | A trial of stage 2. |
| S2-G2 | Not meant | Corrects `design.md` for stage 2. |
| S2-G3 | Not meant | A summary of stage 2's task. |

The wish behind the plan (the human, 2026-11-30: "nodes have a continuous position") may
still stand against the scenes. This reading did not test it.

## done/planning_step_plan.md

SAL-PL-5 built asking another way: the planner ends, its draft is committed, and it runs
again as a new attempt. No session or worktree is kept while a question waits.

| Step | Verdict | Evidence |
|---|---|---|
| A1 | Overtaken | SAL-PL-5p2, SAL-PL-5p5: a right `question`, no session in the step. |
| A2 | Not meant | No step runs over several turns (SAL-PL-5p5). |
| A3 | Not meant | No session is resumed (SAL-PL-5p5). |
| A4 | Overtaken | SAL-PL-5p2. No tool closes a question; the person withdraws one (SAL-PL-5p4). |
| A5 | Not meant | Attempts replace turns (SAL-PL-5p5). |
| A6 | Overtaken | SAL-PL-5p3, SAL-PL-5p4: `TaskState.Questions`, `Threads`. |
| A7 | Overtaken | SAL-PL-5p3: `WaitForAnswers`. |
| A8 | Overtaken | SAL-PL-5p3: the draft is committed, no worktree is kept. |
| A9 | Not meant | No worktree is held for a question (SAL-PL-5p3). |
| A10 | Overtaken | SAL-PL-5p5. |
| A11 | Overtaken | SAL-PL-5p3, SAL-PL-5p5. Unsure that a driver stopped just after recording a question is tested. |
| A12 | Not meant | No session or kept worktree to lose; earlier questions are given again (SAL-PL-5p5). |
| A13 | Overtaken | SAL-PL-5p3: "Declined while it waited on answers". |
| A14 | Wanted | Unsure: nothing about questions found in `SummaryWriter.cs`. |
| A15 | Not meant | Tries a resumed session. |
| B1 | Overtaken | SAL-PL-5p4: `salon answer`. |
| B2 | Overtaken | SAL-PL-5p4: threads on the task's page, in place of talking to the step's node. |
| B3 | Overtaken | SAL-PL-5p3, SAL-PL-7b. |
| B4 | Overtaken | SAL-PL-5p3: the Desk is told the task waits. |
| B5 | Wanted | Unsure: no `QuestionAsked` found in `Salon.Mock`, so the `questions` scene seems to place widgets still. |
| C1 | Overtaken | SAL-PL-5p6. |
| C2 | Overtaken | SAL-PL-5p6, SAL-PL-5p7. |
| C3 | Not meant | `done/resource_queue_plan.md` has since had its points settled and section F built. SAL-PL-7f is the open trial of a planner. |
| D1 | Not meant | The server starts an approved plan's steps (SAL-CN-8 Plan step), so the Desk proposes none of them. |
| D2 | Not meant | As D1; a step is ticked by salon. |
| E1 | Wanted | Unsure: `design.md` names `Texts/plan.md` (about line 415); sections 3, 14 and 16 were not read through. |

## done/resource_queue_plan.md

| Step | Verdict | Evidence |
|---|---|---|
| D5 | Person's | Marked human. |
| F8 | Person's | Marked human, spends. |
| S2 | Wanted | Stretch. No named exclusive resource; claims are memory and processors. |
| S3 | Wanted | Stretch. The queue admits the first waiter first (SAL-CN-6 Claim). |
| S4 | Overtaken | SAL-PL-5r1, SAL-PL-5r2: `running` in `salon.json`. |

## done/rights_plan.md

| Step | Verdict | Evidence |
|---|---|---|
| R2 | Built | `rights` parsed in `SalonJson.cs` (about line 250); `RightsConfigTests`. |
| R3 | Built | `rights` among `AssembledStepGives` (`SalonJson.cs:70`); `StepRightsTests`. |
| R4 | Built | `Events.cs`, `Driver.cs`, `SummaryWriter.cs`; `RightsGrantDriverTests`, `RightsGrantSummaryTests`. |
| R5 | Built | `Desk.cs`; `World/Widgets/ProposalView.razor` shows rights for assembled steps and for a named workflow's (lines 98 to 112). |
| R6 | Built | `WebFetcher.cs`, `fetch` in `Rights.cs` and `StepTools.cs`. `WebFetcherTests` and `FetchToolTests` name each refusal and cap the step lists. |
| R8 | Wanted | Blocked until the user chooses a search provider. No `search` tool; `docs/salon/manual/server.md` says "planned, not built". |
| R9 | Person's | Marked human. `salon.json` has no `rights`. |
| R10 | Person's | Marked human, spends. Waits on R9. |
| R12 | Built | `docs/salon/manual/server.md`, "Rights". |

## standing_texts_plan.md

| Step | Verdict | Evidence |
|---|---|---|
| 8 | Wanted | `Salon.Core/Texts/` has no `desk.md`, `owner.md` or mend template. |
| 9 | Wanted | `reviewed.json` and `docs.json` give the review no `inputs`. |
| 10 | Wanted | No "Your account last time" in `src/`. |
| 11 | Wanted | In part: `AGENTS.md` says reading a built-in resource is not I/O. `CLAUDE.md` does not say where salon's texts are, but for the planner's. R1 and R2 wait on 9 and 10. |
| 13 | Wanted | No earlier review is given to a reviewer. SAL-PL-11a gives retry notes, not reviews. |
| 14 | Wanted | In part SAL-PL-11e, unbuilt: full addresses in `plan.md` and `review-plan.md`. The Desk's, owner's, authors' and reviewers' texts are in no plan; unsure what they say today. |

## styles_plan.md

| Step | Verdict | Evidence |
|---|---|---|
| V2 | Wanted | `salon.css` has `prefers-color-scheme` only; no chosen or second scheme. |
| V3 | Wanted | `#fff` and `rgba` shadows remain in `salon.css` rules. |
| V4 | Wanted | Sizes and corners are written in the rules (`border-radius: 10px`, `font-size: 0.8rem`). |
| V5 | Wanted | In part: `Components/Icon.razor`, `icons/lucide.svg` and its licence. `«`, `»`, `←`, `↑`, `▾`, `▸` are still typed (`Sidebar.razor`, `FolderPicker.razor`, `Outline.razor`, `AskView.razor`, `ChooseView.razor`). |
| L3 | Wanted | The plan's last check says it does not hold; unsure what has been mended since. SAL-PL-9 changes some views, with no pass of this kind. |
| L4 | Wanted | As L3. |
| L5 | Wanted | No test of the page's labels found. |
| S1 | Built | The `look` tool (`done/look_plan.md`; `tools.look` in `salon.json`) takes pictures of mock scenes, light or dark. It is salon's tool, not a script. |

## test_tiers_plan.md

| Step | Verdict | Evidence |
|---|---|---|
| A4 | Wanted | A measurement; not taken here. The plan's own figure is 12 seconds on 2026-11-29. |
| A5 | Built | `CLAUDE.md` and `AGENTS.md` give the `Tier` commands. The plan notes `Speed!=slow` left in two plans, now both under `done/`. |
| B2 | Wanted | `Salon.Engine/Git.cs` still holds a `Git` class. |
| B3 | Wanted | The plan's reading: `Salon.Engine` still defaults to git (`SourceRepositories.cs`), and the CLI and host give none. Not read again. |
| B5 | Wanted | The plan's reading: the scan covers two files. Not read again. |
| D1 | Wanted | Many engine test files still use `new TestRepo(`, such as `SummaryAndCliTests`, `ToolsTests`, `ToolQueueTests`. |
| D2 | Wanted | Host tests still use it, such as `FeedTests`, `MachineTests`. |
| D3 | Wanted | No list of what stays, with reasons, for each class. |
| D4 | Wanted | No measured ceiling recorded. Unsure what the runner's settings hold. |
| D5 | Wanted | Waits on D1 to D3. |

## To take up

The steps marked "Wanted", grouped into the plans they would make. "Touches" names the
approved plans, SAL-PL-9, 11, 12 and 13, and SAL-PL-14, being written, whose steps change
the same files. It is judged from those plans' subjects and the file names they give, not
from a full comparison; a planner is to check it.

| Group | Steps | What it is for | Touches |
|---|---|---|---|
| 1. What reviews and retries are told | desk R1, R2, R3, R10; standing 9, 10, 13 | An author and a reviewer each see what the other said, and findings are not lost. | SAL-PL-11 (a, c: `PromptBuilder.cs`, `TaskState.cs`, `Events.cs`), SAL-PL-13 (c), SAL-PL-14 (c) |
| 2. Standing texts and addresses | standing 8, 11, 14; desk C2; command reports D1 | The Desk's, owner's and mends' words are templates, agents name steps by address, and `CLAUDE.md` is brought up to date. C2 and part of 11 are `CLAUDE.md`, which no workflow writes; D1 is the manual. | SAL-PL-11 (b: `Owner.cs`; e: texts), SAL-PL-12, SAL-PL-13, SAL-PL-14 (d) |
| 3. Measuring from task to task | desk R5, R6, R7 | Slow checks, tests that fail then pass, and lost usage are seen. | SAL-PL-12 (how usage is counted), SAL-PL-9 (`PlanView`, the page), SAL-PL-11 (`Driver.cs`) |
| 4. Small mends | desk R9, R12, H2; command reports A1 | Flaky tests, the small faults of point 11, the commit's time, the readers tried on real logs. | SAL-PL-11 (c, d: `Driver.cs`), SAL-PL-13 (source control types and commits) |
| 5. Source control seam | test tiers B2, B3, B5 | `Salon.Engine` no longer holds or defaults to git. | SAL-PL-11 (c, d), SAL-PL-13 (a, b) |
| 6. Faster tests | test tiers A4, D1 to D5; page pass H1 | Engine and host tests run on the simulation, and the tiers are measured. | The tests of SAL-PL-9, 11, 12, 13 and 14 are in the same projects; best after they land |
| 7. Schemes and icons | styles V2 to V5 | Colours, sizes and symbols are set in one place. | SAL-PL-9 (page, `salon.css`), SAL-PL-12 (d, e), SAL-PL-14 (e) |
| 8. Words on the page | styles L3 to L5 | Every view keeps to `styles/language.md`, and a test holds it. | SAL-PL-9, SAL-PL-11 (f), SAL-PL-12 (d, e), SAL-PL-14 (e) |
| 9. What plans and questions still lack | plan execution P4, E6, G4, G5; planning step A14, B5, E1 | Plan steps that are plans, escalations shown where they began, a landing and an escalation in the mock, questions in summaries and the mock, and the design brought in line. | SAL-PL-9 (page), SAL-PL-11 (page, `PlanView.cs`), SAL-PL-14 (questions) |
| 10. Queue stretch | resource queue S2, S3 | Named resources and small claims going first. Neither has shown a need. | None seen |
| 11. Waiting on the person's choice | desk R4; rights R8 | What the gate is for, and a `search` right once a provider is chosen. Neither can be planned before the choice. | R4: none, no code until settled. R8: SAL-PL-12, SAL-PL-13 (`McpToolServer.cs`), SAL-PL-13, SAL-PL-14 (`StepTools.cs`) |

## Since 2026-12-04

Read 2026-12-10 from the plans with an address. The rows and groups above are left as read
on 2026-12-04.

- **Taken up.** SAL-PL-15 took desk R3 (group 1) and R6 (group 3) and left R5. SAL-PL-17f
  built R6. SAL-PL-17 did not take R5, R7, command reports A1, or test tiers A4 and D1 to
  D5. SAL-PL-21, approved and not landed, takes group 6 but for page pass H1, and SAL-PL-21w
  brings `test_tiers_plan.md` into line with it.
- **Moved to `done/`, 2026-12-10.** The eight plans whose headings here begin `done/`.
  Their wanted steps are listed in `stretch_goals_plan.md`, "Moved 2026-12-10", and stay in
  groups 6, 9, 10 and 11 above.
- **Not taken.** Groups 1 (but for R3), 2, 4, 5, 7, 8, 9, 10 and 11.

What the person was offered as the order to take them, 2026-12-10: group 2 next, with the
recommendations of `research_notes/Technical writing/asd_ste100.md` for
`styles/language.md`, since the Desk's, owner's and mends' words must be templates before a
test can hold them to that file; then group 1, which changes the same texts; groups 4 and 5
after SAL-PL-21 lands, since they change the same test projects.
