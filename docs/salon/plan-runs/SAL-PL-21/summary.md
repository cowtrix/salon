---
plan: SAL-PL-21
outcome: finished
approved: 2026-12-05T05:51:17Z
ended: 2026-12-12T00:26:10Z
branch: sal/pl-21
into: main
base: 9a2c687c4ba2bc66052a27c8136aab1a1c7baacd
tokens: 26218885
budget: 28687500
---

# Plan SAL-PL-21

Finished: its last gate, t, landed in main.

## Steps

- **a** **Say what to test.** `AGENTS.md` gains the section "What to test", and `src/Salon.Core/Texts/plan.md`, `src/Salon.Core/Texts/review-plan.md` and the roles in `src/Salon.Core/StepLibrary.cs` change, each exactly as the part "The words" of SAL-PL-21 and the person's answer under "Decided" give them. The sentence "One held by no test is held by these words alone" in `AGENTS.md` stays. Existing tests under `tests/` that copy a changed text are removed or cut down to computed behaviour, and no new test of the words is added. The test `The_planner_is_told_the_form_of_a_questions_entry_and_the_reviewer_that_salon_may_have_written_one` in `tests/Salon.Core.Tests/PlanWorkflowTests.cs` keeps its assertion of the paragraph in `Texts/plan.md` on a question's entry, which is the hold on a form salon parses until SAL-PL-21b writes a stand-in.
  Size: small. SAL-TK-254 (112,105 weighted tokens): merged.
- **b** **Hold formats before the cut.** Tests in `tests/Salon.Core.Tests` take the "Written on option a." line and the headings of a plan's questions out of `Texts/plan.md` and give them to the parser in `PlanQuestions.cs`, as `The_planners_example_step_has_a_title_salon_reads` does for a step. A further test finds every event type of `src/Salon.Core/Events.cs` by reflection and shows that each has a discriminator and survives a round trip.
  Size: small. SAL-TK-255 (193,901 weighted tokens): merged.
- **c** **Run the page's other scripts.** New tests in `tests/Salon.Engine.Tests/Scripts/` run `chat.js` and `tooltip.js` in the browser and cover what the tests that quote those scripts as text claim, and that the `data-jump` markup the component writes is what `chat.js` acts on. The quoting tests in `tests/Salon.UI.Tests/ChatTests.cs`, and any like them for `tooltip.js`, are then removed as "How a deletion is checked" says. `SkinSeamTests` gains a test that no file of `src/Salon.UI` outside `Plane/`, other than `Pages/PlanePage.razor`, names `Salon.UI.Plane`.
  Size: large. SAL-TK-259 (257,628 weighted tokens): merged.
- **d** **Mend tests that fail when busy.** Every test under `tests/Salon.Engine.Tests`, `tests/Salon.Host.Tests` and `tests/Salon.Providers.ClaudeCode.Tests` that asserts elapsed time or waits with a deadline is judged: the part "What is there already" lists the known ones, and a search for `Elapsed`, `Stopwatch` and `WaitAsync` finds others. A test that only measures speed, such as `A_mint_and_its_commit_are_quick_and_this_is_measured` and any in `CatalogueMarkTests` that counts nothing, is removed. A test where time is the behaviour compares against an event or a made clock where one can be had, and otherwise against a bound many times a loaded machine's, still far below what the fault would take. A lower bound stays where only wrong code can break it. The step's last message names each test judged and what was done.
  Size: unmarked. SAL-TK-256 (397,436 weighted tokens): merged.
- **e** **Publish fewer builds.** In `tests/Salon.Host.Tests`, `InstallTests` and `InstallSourceInstalledTests` share one `InstalledSalon` through an xunit collection, the two tests that delete the marker share one rebuild, and `PublishedBuildTests` asks its questions of the installed version, so that the `slow` tier makes three successful publishes and one failing build, with every behaviour asserted now still asserted. The theory of commands that an installed salon hands elsewhere, in `InstallTests.cs`, becomes a first-tier test over the list in `src/Salon.Cli/Program.cs` (`Elsewhere`), made reachable to tests, with two rows left in `slow`. Which commands the list takes does not change. The step runs the `slow` classes and reports the builds made and the time taken.
  Size: unmarked. SAL-TK-260 (175,503 weighted tokens): merged.
- **x** **The rule and the mended tests land.** The person runs all of `dotnet test` on the plan's branch, reads the rule in `AGENTS.md` and salon's changed texts, and once it has landed installs salon from the repository's branch, so that the rule and the mended timing tests are in use before the cuts are done.
  Landed 2026-12-10T13:47:29Z.
- **f** **Cut fixed wording outside the page.** In the test projects other than `Salon.UI.Tests` and `Salon.Eval.Tests`, a test whose subject is a text salon wrote and nothing reads (a template, a role, a standing text with fixed arguments, a usage line), including assertions that an older wording is absent, is removed, and a test with computed behaviour as well is rewritten to the headings' presence and the supplied values. The part "What stays, though it looks like a pin" decides what is kept, and each kept string says in the test what reads it. The step reports as "How a deletion is checked" says.
  Size: large. SAL-TK-283 (359,328 weighted tokens): merged. SAL-TK-286 (334,530 weighted tokens): merged. SAL-TK-288 (382,332 weighted tokens): merged. SAL-TK-292 (1,042,774 weighted tokens): merged. SAL-TK-299 (332,177 weighted tokens): merged.
- **f.1** **Cut Desk and prompt wording.** In `AssemblyTests`, `DeskTests`, `DeskWritesTests`, `DeskFrictionTests`, `PlanStepTextsTests`, `PlanWorkflowTests`, `PromptTests`, `StepStandingTests` and `TextsTests` of `Salon.Core.Tests`, a test whose subject is a text salon wrote and nothing reads is removed, and one with computed behaviour as well is rewritten to the headings' presence and the supplied values, as "What stays, though it looks like a pin" decides and "How a deletion is checked" reports.
  Done, and by no task of the plan.
- **f.2** Cut the remaining fixed wording in `Salon.Core.Tests`, `StepRulesTests` included, and `Salon.Tools.Mcp.Tests`, and in `DeskNotesStandingTests`, `OwnerNewsTests` and `DriverTests` of `Salon.Engine.Tests`, as step f says.
  SAL-TK-286: merged.
- **f.3** Cut the remaining fixed wording, as step f says, in the role texts, usage lines, owner standing text, plan workflow, tool list, conflict and territory refusal tests of `Salon.Engine.Tests`, and the first-turn and second-server tests of `Salon.Host.Tests`.
  SAL-TK-288: merged.
- **f.4** Cut fixed wording, as step f says, in `PlanBudgetTests`, `PlanChangeTests`, `PlanSummaryTests`, `DeskRoomTests`, `EscalationTests` and `Salon.Providers.ClaudeCode.Tests`.
  SAL-TK-292: merged.
- **f.5** Cut the remaining fixed wording, as step f says, in the other files of `Salon.Engine.Tests` and `Salon.Host.Tests` not done by f.1 to f.3.
  SAL-TK-299: merged.
- **g** **Cut constants and shape.** In the same projects as SAL-PL-21f, tests go that assert a constant, default, name, list or template's steps that nothing outside reads; a written form with no reader under `src/`, checked by search; that something removed stays removed; that code behaves "as it did" after a finished rewrite; or that cannot fail, such as a result compared with itself. The empty file `tests/Salon.Host.Tests/TempSlowSeekTests.cs` is deleted, `No_other_project_references_the_contract_yet` is removed, and the two tests of `SummaryAndCliTests` that return at once without `SALON_LIVE` are marked `live`. Scans that `AGENTS.md` names stay. The step reports as "How a deletion is checked" says.
  Size: unmarked. SAL-TK-300 (943,700 weighted tokens): merged.
- **g.1** Cut written-form, template-shape, removed-thing and as-before tests of constants and shape in the Core, Engine and Host tests, delete the empty test file and mark the SALON_LIVE tests live.
  Done, and by no task of the plan.
- **g.2** Judge the remaining tests of constants and shape outside the page, in Providers.ClaudeCode, Tools.Mcp and what is left of Core, Engine and Host, and run the changed process classes.
  Done, and by no task of the plan.
- **h** **Cut tests of fakes outside the page.** In `tests/Salon.Engine.Tests` and the other projects of SAL-PL-21f, tests whose subject is `FakeProvider`, `TableCommandRunner`, `SimulatedTestRepo` or the simulation's extras beyond the contract are removed, as are driver tests in `SimulatedTestRepoDriverTests` that repeat another. `SimulatedVersusGitTests`, the contract suite and any test that stops a fixture passing for nothing stay. A behaviour of a double that other tests rely on and that no using test would show broken keeps one test. The step reports as "How a deletion is checked" says.
  Size: unmarked. SAL-TK-302 (529,207 weighted tokens): merged.
- **j** **Make the simulation ready.** For each `process` class under `tests/Salon.Engine.Tests` and `tests/Salon.Host.Tests` that uses `TestRepo`, the step's last message says whether each test can run on `SimulatedTestRepo`, and where not, which of lines, bytes, links, hooks, git's diff, a started `salon`, a real command or a real clock holds it back; it also says whether `DeskRoom`, `DeskFeed` and `Catalogue` can be built with no git, and how `TestTierTests` judges them. Missing helpers are added to `SimulatedTestRepo`, with an extension for `TaskArchive` that the scan does not take for a starter, as `SimulatedTestRepoDrivers` is for `Driver`. Where the simulation answers differently from git on something the contract promises, the contract suite gains the case and `src/Salon.SourceControl.Simulated` is mended; no merge by lines is added. About a dozen driver tests that run a task end to end on git (reaching the gate, a failing check, a merge, a conflict, a rejection, a resume) are named and gathered in one `process` class that says it is the set.
  Size: large. SAL-TK-304 (729,254 weighted tokens): merged.
- **k** **Move engine tests off git.** Every test of `tests/Salon.Engine.Tests` that SAL-PL-21j's classes of reason do not hold back, and that is not in the named end-to-end set, an adapter test or a test of salon being tricked through git, runs on `SimulatedTestRepo` in the first tier with the same assertions; the largest files, such as `DeskRoomTests`, `CatalogueTests`, `ToolQueueTests`, `CannotDoTests` and `SummaryAndCliTests`, are among those read. Each test or class that still uses `TestRepo` has a comment above its `process` mark saying why. The step reports as "How a deletion is checked" says, with the first tier's time before and after.
  Size: large. SAL-TK-305 (340,594 weighted tokens): merged. SAL-TK-309 (655,267 weighted tokens): merged. SAL-TK-310 (567,002 weighted tokens): merged.
- **k.1** **Move the Desk engine tests off git.** `NamingTests`, `AssembledStartTests`, `CannotDoTests`, `DeleteToolTests`, `LimitDrivingTests`, `ProviderLimitDrivingTests` and the Desk and dispatch classes run on `SimulatedTestRepo` in the first tier with the same assertions.
  Done, and by no task of the plan.
- **k.2** Move off git, as k says, the engine tests that use `TestRepo` outside `CheckQueueTests`, `ToolQueueTests`, `ToolsTests` and `CatalogueTests`, each test or class that stays on `TestRepo` saying why above its `process` mark, and report as "How a deletion is checked" says.
  SAL-TK-309: merged.
- **k.3** Move off git the same way `CheckQueueTests`, `ToolQueueTests`, `ToolsTests` and the movable tests of `CatalogueTests`, each test or class that stays on `TestRepo` saying why above its `process` mark, and report as "How a deletion is checked" says, with the first tier's time before and after.
  SAL-TK-310: merged.
- **m** **Move host tests to the first tier.** Tests of `tests/Salon.Host.Tests` that need git only as a fixture, such as feed tests in `DeskTests` whose subject is a conversation log, move to the simulation and the first tier where the host can be given the simulation; where the host cannot, the step's last message says so and the tests stay. Tests of `tests/Salon.Host.Tests` that start nothing, such as some in `ServeTests`, lose a class's `process` mark. Each class or test of `tests/Salon.Host.Tests` that still uses `TestRepo` has a comment above its `process` mark saying why. The step reports as "How a deletion is checked" says.
  Size: unmarked. SAL-TK-311 (658,782 weighted tokens): merged. SAL-TK-312 (501,547 weighted tokens): merged. SAL-TK-313 (452,421 weighted tokens): merged.
- **m.1** Move the Desk feed, Desk wake, Desk notes and folder task feed tests of `tests/Salon.Host.Tests` to the simulation and the first tier.
  Done, and by no task of the plan.
- **m.2** Move the other host tests that need git only as a fixture to the simulation and the first tier, say where the host cannot be given the simulation, in which case the tests stay, and report as "How a deletion is checked" says.
  SAL-TK-312: merged.
- **m.3** Take the `process` mark off the host tests that start nothing, say why above the `process` mark of each class or test of `tests/Salon.Host.Tests` that still uses `TestRepo`, and report as "How a deletion is checked" says.
  SAL-TK-313: merged.
- **u** **Share the host page's fixture.** The tests of the class `HostTests` in `tests/Salon.Host.Tests/HostTests.cs` that write nothing share one repository, one set of tasks and one server through an xunit fixture, and a test that writes keeps a repository and server of its own. Every behaviour asserted before is still asserted, and the comment above the `process` mark of each class that uses `TestRepo` stays true. The step runs the changed classes and reports the time they take before and after.
  Size: small. SAL-TK-314 (127,784 weighted tokens): merged.
- **v** **Hold the reason for starting git.** `TestTierTests` in `tests/Salon.Core.Tests` gains a test that fails where a class or test using `TestRepo`, outside `tests/Salon.Core.Tests/SourceControl`, has no comment above its `process` mark, with a made-up source showing that the new test can fail. A class or test under `tests/` that the new test finds without a comment is given one that says why git is started.
  Size: small. SAL-TK-315 (210,734 weighted tokens): merged.
- **w** **Bring the tiers plan into line.** `docs/salon/plans/test_tiers_plan.md` is changed to match the code: the part "Tiers" states the rule on the comment above a `process` mark; D1 and D2 gain a note of what SAL-PL-21k and SAL-PL-21m moved and what stayed; D3 is rewritten to say that the reason for each class that stays is that comment, held by `TestTierTests`; D5 is rewritten to say that the scan requires the comment and does not refuse `TestRepo`; D4 stays as written; and the status lines at the top and under section D say what is now so. No box of `test_tiers_plan.md` is ticked. A reviewer holds each changed sentence against the files under `tests/`.
  Size: small. SAL-TK-316 (361,091 weighted tokens): merged.
- **n** **Cut the page's wording and constants.** In `tests/Salon.UI.Tests`, tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed, such as `The_two_task_lists_are_gone` and `Nothing_in_Plane_reads_a_zoom_band`, and of "renders as it did" are removed or rewritten, with "What stays, though it looks like a pin" deciding. A page state with a branch in the component keeps a test of what is offered. Timing assertions in `MarkdownTests`, and any the page-timing test of SAL-PL-19a makes, are treated as the author's choice on timing says. The step reports as "How a deletion is checked" says.
  Size: large. SAL-TK-284 (603,044 weighted tokens): merged. SAL-TK-287 (318,993 weighted tokens): merged. SAL-TK-290 (794,054 weighted tokens): merged. SAL-TK-294 (613,521 weighted tokens): merged.
- **n.1** Cut the page's named tests of removed things, the source scans and wording tests found by name, and the speed bounds in `MarkdownTests`, with the report
  Done, and by no task of the plan.
- **n.2** Judge the tests found by searching for removed things and "renders as it did", by name and by what they assert is absent, and cut or rewrite them with "What stays" deciding, with the report
  Done, and by no task of the plan.
- **n.3** In tests/Salon.UI.Tests, files AddressUiTests to FrictionPageTests by name, cut or rewrite the remaining tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed and of "renders as it did", with "What stays" deciding and a page state with a branch keeping a test of what is offered, with the report
  SAL-TK-287: merged.
- **n.4** Do the same for the files of tests/Salon.UI.Tests from GivenUpUiTests to OutlineTests by name, and PageTests, PlanColumnTests, ProposalViewTests, RepositoryTests and SidebarTests, without the Markdown and Mock files, with the report
  SAL-TK-290: merged.
- **n.5** Do the same for the Markdown and Mock files and the other files of tests/Salon.UI.Tests from PlanOutlineTests to WorldSessionTests by name, with the report
  SAL-TK-294: merged.
- **p** **Cut tests of mock scenes.** In `tests/Salon.UI.Tests`, tests that assert what a scene of `src/Salon.Mock` holds or what a pretend command does, such as most of `MockTests`, `MockInterveneTests` and `QueueSceneTests`, are removed. Tests stay that show a scene's tasks are folded from events and mapped as real ones, that every kind of node is in some scene, and that a scene `look` is told to show exists. A page behaviour that was tested only through a mock keeps a test of the component. The step reports as "How a deletion is checked" says.
  Size: unmarked. SAL-TK-296 (544,189 weighted tokens): merged.
- **q** **Cut tests of markup and numbers.** In `tests/Salon.UI.Tests`, tests of tag names, class lists, child order, coordinates recomputed by a component's own formula and quoted stylesheet declarations are removed, or rewritten to what a person sees or does. Layout properties (nothing overlaps, nothing moved, order), computed stylesheet rules and attributes a script, style or screen reader depends on stay and say what depends on them. `HostSourceTests` and `SkinSeamTests` stay. The step reports as "How a deletion is checked" says. Markup assertions in `tests/Salon.Host.Tests/HostTests.cs` are left to SAL-PL-21r, because SAL-PL-21m and SAL-PL-21u may change that file.
  Size: large. SAL-TK-298 (1,283,475 weighted tokens): merged.
- **r** **Merge duplicate tests.** Across `tests/` but `Salon.Eval.Tests`, a test whose fault a broader test would catch is removed, tests of one behaviour over one setup are merged, a fact asserted in several files (such as `Desk.StandingOf`'s strings) is asserted once, and files named for a round of work (`PlaneSecondPassTests`, `PlaneThirdPassTests`, `BarAndArchiveFixTests`, `NamedTaskAndDeskFixTests`) give what is new in them to the file of the thing tested. `MarkdownTextTests` is merged into `MarkdownTests`. The contract suite is merged by member with every promise still asserted. Markup assertions left in `HostTests.cs` are judged as in SAL-PL-21q. The step reports as "How a deletion is checked" says.
  Size: large. SAL-TK-317 (543,185 weighted tokens): merged. SAL-TK-318 (677,251 weighted tokens): merged. SAL-TK-319 (536,249 weighted tokens): merged. SAL-TK-320 (722,614 weighted tokens): merged. SAL-TK-321 (626,208 weighted tokens): merged. SAL-TK-322 (307,958 weighted tokens): merged. SAL-TK-323 (777,292 weighted tokens): merged. SAL-TK-324 (341,378 weighted tokens): merged. SAL-TK-325 (490,419 weighted tokens): merged. SAL-TK-326 (969,275 weighted tokens): merged. SAL-TK-327 (374,973 weighted tokens): merged. SAL-TK-330 (1,115,709 weighted tokens): merged. SAL-TK-335 (305,055 weighted tokens): merged. SAL-TK-337 (322,193 weighted tokens): merged. SAL-TK-339 (538,248 weighted tokens): merged. SAL-TK-341 (444,046 weighted tokens): merged.
- **r.1** `MarkdownTextTests` is merged into `MarkdownTests`, and the markup assertions left in `HostTests.cs` are judged as in SAL-PL-21q.
  Done, and by no task of the plan.
- **r.2** `PlaneSecondPassTests`, `PlaneThirdPassTests`, `BarAndArchiveFixTests` and `NamedTaskAndDeskFixTests` give what is new in them to the file of the thing tested.
  SAL-TK-318: merged.
- **r.3** The contract suite is merged by member with every promise still asserted.
  SAL-TK-319: merged.
- **r.4** `Desk.StandingOf`'s strings are asserted once.
  Done, and by no task of the plan.
- **r.6** Every other fact asserted in several files is asserted once.
  SAL-TK-320: merged.
- **r.5** In `Salon.Providers.ClaudeCode.Tests` and `Salon.Tools.Mcp.Tests`, a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged; the step reports as "How a deletion is checked" says.
  SAL-TK-321: merged.
- **r.7** In `Salon.Host.Tests`, a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged; the step reports as "How a deletion is checked" says.
  SAL-TK-322: merged.
- **r.8** In `Salon.Core.Tests`, a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged; the step reports as "How a deletion is checked" says.
  SAL-TK-323: merged.
- **r.9** In `Salon.UI.Tests`, the files `PlaneLayoutTests`, `PlaneSceneTests`, `PlaneTests` (its plan tests), `PlaneStepOutTests`, `PlaneFollowTests` and `PlaneStableLayoutTests`: a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged.
  SAL-TK-324: merged.
- **r.10** In `Salon.UI.Tests`, the files named `Plane*` not named in the first part, and `PlaneTests` outside `PlaneWithAPlanTests`: remove a test a broader one would catch and merge tests of one behaviour over one setup.
  SAL-TK-325: merged.
- **r.12** Duplicates removed and merged in `Salon.UI.Tests` for Archive, Bar, Chat, ChatState, ColumnCrumbs, CommandBar, CommandReportUi, Command, ConversationModel, DeclinedUi, Direction, FrictionPage, GivenUpUi, Layer, LongText and ProposalView tests
  SAL-TK-327: merged.
- **r.13** The same in the `Salon.UI.Tests` files not yet swept: AddressUi, ChangeSign, DeskNotesPanel, Folder, GrantedStepDetail, Icon, InterveningUi, LimitUi, MachineBlock, MainLayout, Markdown, MergeNode, MergeUi, Mock, OneChat, OneTaskStep, Outline, Page, PlanColumn, PlanOutline, PlanOwner, QueuedStepDetail, Repository, Scope, SendBackAndFind, SentMoveUi, Sidebar, SkinContract, StopTask, StructuredTip, TaskGraphGeometry, TaskQuestionsUi, Tooltip, TurnFigures, UnchangedPassPage, UsageMeter, UsagePage, WaitsInside, WeightedBudgetUi, WorldColumn, WorldFrame, WorldSession
  SAL-TK-330: merged.
- **r.11** In the `Catalogue*`, `Repository*`, `StepMark*`, `ArchivedTasks`, `TaskArchive*`, `SpendingLimit*` and `DeskNote*` test files of `Salon.Engine.Tests`, a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged.
  SAL-TK-326: merged.
- **r.14** The same in these files of `Salon.Engine.Tests`: ApprovedPlanRulesTests, AssembledStartTests, CannotDoTests, CheckRerunTests, CheckStepRerunTests, CheckTurnTests, ClaimWarningsTests, CommandReportWordingTests, CommandRunnerSeamTests, CommandRunsTests, CommitCommandTests, CommitLinesTests, DeclineAndTagTests, DeleteToolTests, DescribeChangeRunTests, DeskEscalationTests, DeskFrictionReadingTests, DeskGateTests, DeskMergedInLastCommitTests, DeskRepositoryStateToolTests, DocsWorkflowTests, FrictionListTests, FrictionSummaryTests, HumanMovesSummaryTests, KeptReplyTests, LimitResetTests, MergeBackTests and NoAnswerTests.
  SAL-TK-335: merged.
- **r.15** The same in FetchToolTests, WebFetcherTests, LookToolTests, PageLookerTests, HeadlessBrowserTests, StopTaskTests, StoppedAtItsTimeTests, RetryAfterTests, RetryWaitTests, StandingChangeTests, UpToDateTests, RunningTasksTests, StepFilesTests, StepLibraryTemplateTests, ReportToolTests, ReportFrictionRunTests, RecordedReplyTests, RightsGrantDriverTests, RightsGrantSummaryTests and RightsTests.
  SAL-TK-337: merged.
- **r.16** The same in these files of Salon.Engine.Tests: ConversationArchitectureTests, ConversationHostChecksTests, ConversationHostRunTests, ConversationRefusalTests, DeskRoomTests, DeskRoomWritesTests, DeskTurnRulesTests, OwnerMendTests, OwnerNewsTests, OwnerRoomTests, PlanApprovalTests, PlanBudgetTests, PlanBuildingTests, PlanCarryTests, PlanGateMovesTests, PlanLandingTests, PlanMovesTests, PlanRewritingTests, PlanSchedulerTests, PlanSummaryTests and PlanTaskTests.
  SAL-TK-339: merged.
- **r.17** The same in the files of Salon.Engine.Tests not yet swept: AddressEngineTests, CheckQueueGitTests, CheckQueueTests, DriverSourceControlSeamTests, DriverTests, EndToEndOnGitTests, EscalationTests, GitSourceControlTests, HardeningTests, InterveningTests, LimitDrivingTests, MergeSafetyTests, NamingTests, PartsTests, PlanAddressStartTests, PlanAddressingTests, PlanBehindLogTests, PlanChangeTests, PlanChecksBegunTests, PlanChecksHeldTests, PlanChecksStoppedTests, PlanConflictTests, PlanDeclineTests, PlanFinishingTests, PlanMarkDoneTests, PlanNoteTests, PlanPricingTests, PlanRecheckTests, PlanShowTests, PlanTerritoryCheckTests, PlanTerritoryTests, PlanTerritoryWriteTests, PlanTickConflictTests, PlanWorkflowTests, PromptAndScratchTests, ProviderLimitDrivingTests, QuestionWaitTests, ReadingTests, RecordsTests, ResourceQueueTests, ResumeTests, ReviewFixTests, SimulatedScenarioTests, SimulatedVersusGitTests, StalledTaskTests, StoppedCheckTests, SummaryAndCliTests, TaskBudgetTests, ToolProcessTests, ToolQueueGitTests, ToolQueueTests, ToolsGitTests, ToolsTests, UnchangedPassStoreTests and every test file in Scripts.
  SAL-TK-341: merged.
- **s** **Thin theory rows.** In every theory under `tests/` but `Salon.Eval.Tests`, rows are kept that reach a branch or boundary of their own or are a different way in, and the rest go; generated rows are cut to the distinct cases. The tables that "What stays, though it looks like a pin" names are kept whole. The step's last message names each theory thinned, the rows before and after and the branch each kept row reaches, and reports counts as "How a deletion is checked" says.
  Size: unmarked. SAL-TK-342 (363,666 weighted tokens): merged. SAL-TK-343 (894,844 weighted tokens): merged.
- **s.1** Thin theory rows in Salon.Core.Tests: AddressTests, PlanTests, PlanPartsTests, LookToolTests, the claims, ignores, weights and limits settings theories, and one theory or a few each in DeleteFiles, Texts, CheckTimeout, Prompt, Validator, TaskSteps, StepLibrary, JsonAndGlob, ScopeConfig, CommitMessage and DescribeChange tests.
  Done, and by no task of the plan.
- **s.2** Thin theory rows, keeping the What-stays tables whole, in all of Salon.Engine.Tests, Salon.Host.Tests, Salon.Providers.ClaudeCode.Tests, Salon.Tools.Mcp.Tests and Salon.UI.Tests, and in the Salon.Core.Tests theories the first part does not name or did not judge (including the other theories of ValidatorTests and ScopeConfigTests); report rows, branches and counts.
  SAL-TK-343: merged.
- **t** **The cut lands.** The person runs all of `dotnet test` on the plan's branch, and sets the counts by tier, the times and the builds the `slow` tier makes against those before SAL-PL-21a, which the earlier steps' last messages give, and reads the rule in `AGENTS.md`.
  Landed 2026-12-12T00:26:10Z.

## Mends

- SAL-TK-268: merged.
- SAL-TK-306: merged.
- SAL-TK-308: merged.

## Landings

- 2026-12-10T03:59:48Z gate x: approved by cowtrix.
- 2026-12-10T04:45:54Z gate x: the approval was withdrawn. sal/pl-21 is at 3310c6cfdff289797e02907a9a98ab4d11c36a1c, and what was approved is 73ab6b4964a1a2f1b5f51557ba9462aff9244434.
- 2026-12-10T13:45:02Z gate x: approved by cowtrix.
- 2026-12-10T13:46:32Z gate x: checks at 76df379ce886. No check was run there. Carried: 'build' passed at dba3255eb99a (35 paths changed since); 'test' passed at dba3255eb99a (35 paths changed since); 'process' passed at dba3255eb99a (35 paths changed since).
- 2026-12-10T13:47:29Z gate x: landed.
- 2026-12-12T00:25:46Z gate t: approved by cowtrix.
- 2026-12-12T00:26:10Z gate t: landed.

## Carried after taking in

- 2026-12-10T13:45:48Z checks at 76df379ce886. No check was run there. Carried: 'build' passed at dba3255eb99a (35 paths changed since); 'test' passed at dba3255eb99a (35 paths changed since).
- 2026-12-11T13:18:01Z checks at 56850d9f73d4. No check was run there. Carried: 'build' passed at 2d35c9408223 (1 path changed since); 'test' passed at 2d35c9408223 (1 path changed since).

## Changes

- 2026-12-05T06:29:47Z change 1 proposed: Adds gate x after a, b, d and e (not c, which waits on SAL-PL-19s) so the testing rule and mended timing tests reach main and get installed before the cuts.
  - Added: - [ ] [[x]] {after a, b, d, e; gate} **The rule and the mended tests land.** The person runs all of `dotnet test` on the plan's branch, reads the rule in `AGENTS.md` and salon's changed texts, and once it has landed installs salon from the repository's branch, so that the rule and the mended timing tests are in use before the cuts are done.
- 2026-12-05T06:30:02Z change 1: approved by cowtrix.
- 2026-12-10T00:57:01Z change 2 proposed: Makes SAL-PL-21f and 21n wait on gate x, so the plan's tree shows the cuts following the early landing; nothing else changes.
  - Changed f, which was: - [ ] [[f]] {after b, d, e, SAL-PL-20d, SAL-PL-20g; large} **Cut fixed wording outside the page.** In the test projects other than `Salon.UI.Tests` and `Salon.Eval.Tests`, a test whose subject is a text salon wrote and nothing reads (a template, a role, a standing text with fixed arguments, a usage line), including assertions that an older wording is absent, is removed, and a test with computed behaviour as well is rewritten to the headings' presence and the supplied values. The part "What stays, though it looks like a pin" decides what is kept, and each kept string says in the test what reads it. The step reports as "How a deletion is checked" says.
  - and would be: - [ ] [[f]] {after b, d, e, x, SAL-PL-20d, SAL-PL-20g; large} **Cut fixed wording outside the page.** In the test projects other than `Salon.UI.Tests` and `Salon.Eval.Tests`, a test whose subject is a text salon wrote and nothing reads (a template, a role, a standing text with fixed arguments, a usage line), including assertions that an older wording is absent, is removed, and a test with computed behaviour as well is rewritten to the headings' presence and the supplied values. The part "What stays, though it looks like a pin" decides what is kept, and each kept string says in the test what reads it. The step reports as "How a deletion is checked" says.
  - Changed n, which was: - [ ] [[n]] {after c, d, SAL-PL-19s; large} **Cut the page's wording and constants.** In `tests/Salon.UI.Tests`, tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed, such as `The_two_task_lists_are_gone` and `Nothing_in_Plane_reads_a_zoom_band`, and of "renders as it did" are removed or rewritten, with "What stays, though it looks like a pin" deciding. A page state with a branch in the component keeps a test of what is offered. Timing assertions in `MarkdownTests`, and any the page-timing test of SAL-PL-19a makes, are treated as the author's choice on timing says. The step reports as "How a deletion is checked" says.
  - and would be: - [ ] [[n]] {after c, d, x, SAL-PL-19s; large} **Cut the page's wording and constants.** In `tests/Salon.UI.Tests`, tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed, such as `The_two_task_lists_are_gone` and `Nothing_in_Plane_reads_a_zoom_band`, and of "renders as it did" are removed or rewritten, with "What stays, though it looks like a pin" deciding. A page state with a branch in the component keeps a test of what is offered. Timing assertions in `MarkdownTests`, and any the page-timing test of SAL-PL-19a makes, are treated as the author's choice on timing says. The step reports as "How a deletion is checked" says.
- 2026-12-10T04:45:31Z change 2: approved by cowtrix.
- 2026-12-11T02:09:13Z change 3 proposed: Budget used up (11.08M of 11M); k, m, u, v, w, r and s remain before gate t, estimated at about 8M more.
  - Added: - [ ] [[f.1]] **Cut Desk and prompt wording.** In `AssemblyTests`, `DeskTests`, `DeskWritesTests`, `DeskFrictionTests`, `PlanStepTextsTests`, `PlanWorkflowTests`, `PromptTests`, `StepStandingTests` and `TextsTests` of `Salon.Core.Tests`, a test whose subject is a text salon wrote and nothing reads is removed, and one with computed behaviour as well is rewritten to the headings' presence and the supplied values, as "What stays, though it looks like a pin" decides and "How a deletion is checked" reports.
  - Added: - [ ] [[f.2]] Cut the remaining fixed wording in `Salon.Core.Tests`, `StepRulesTests` included, and `Salon.Tools.Mcp.Tests`, and in `DeskNotesStandingTests`, `OwnerNewsTests` and `DriverTests` of `Salon.Engine.Tests`, as step f says.
  - Added: - [ ] [[f.3]] Cut the remaining fixed wording, as step f says, in the role texts, usage lines, owner standing text, plan workflow, tool list, conflict and territory refusal tests of `Salon.Engine.Tests`, and the first-turn and second-server tests of `Salon.Host.Tests`.
  - Added: - [ ] [[f.4]] Cut fixed wording, as step f says, in `PlanBudgetTests`, `PlanChangeTests`, `PlanSummaryTests`, `DeskRoomTests`, `EscalationTests` and `Salon.Providers.ClaudeCode.Tests`.
  - Added: - [ ] [[f.5]] Cut the remaining fixed wording, as step f says, in the other files of `Salon.Engine.Tests` and `Salon.Host.Tests` not done by f.1 to f.3.
  - Added: - [ ] [[g.1]] Cut written-form, template-shape, removed-thing and as-before tests of constants and shape in the Core, Engine and Host tests, delete the empty test file and mark the SALON_LIVE tests live.
  - Added: - [ ] [[g.2]] Judge the remaining tests of constants and shape outside the page, in Providers.ClaudeCode, Tools.Mcp and what is left of Core, Engine and Host, and run the changed process classes.
  - Added: - [ ] [[n.1]] Cut the page's named tests of removed things, the source scans and wording tests found by name, and the speed bounds in `MarkdownTests`, with the report
  - Added: - [ ] [[n.2]] {after n.1} Judge the tests found by searching for removed things and "renders as it did", by name and by what they assert is absent, and cut or rewrite them with "What stays" deciding, with the report
  - Added: - [ ] [[n.3]] {after n.1} In tests/Salon.UI.Tests, files AddressUiTests to FrictionPageTests by name, cut or rewrite the remaining tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed and of "renders as it did", with "What stays" deciding and a page state with a branch keeping a test of what is offered, with the report
  - Added: - [ ] [[n.4]] {after n.1} Do the same for the files of tests/Salon.UI.Tests from GivenUpUiTests to OutlineTests by name, and PageTests, PlanColumnTests, ProposalViewTests, RepositoryTests and SidebarTests, without the Markdown and Mock files, with the report
  - Added: - [ ] [[n.5]] {after n.1} Do the same for the Markdown and Mock files and the other files of tests/Salon.UI.Tests from PlanOutlineTests to WorldSessionTests by name, with the report
  - Budget: 8000000 weighted tokens more, 19000000 in all.
- 2026-12-11T05:19:45Z change 4 proposed: Budget used up again (14.03M of 13.75M); m.2, m.3, u, v, w, r and s remain before gate t, estimated at about 6M. Replaces change 3's 8M.
  - Added: - [ ] [[f.1]] **Cut Desk and prompt wording.** In `AssemblyTests`, `DeskTests`, `DeskWritesTests`, `DeskFrictionTests`, `PlanStepTextsTests`, `PlanWorkflowTests`, `PromptTests`, `StepStandingTests` and `TextsTests` of `Salon.Core.Tests`, a test whose subject is a text salon wrote and nothing reads is removed, and one with computed behaviour as well is rewritten to the headings' presence and the supplied values, as "What stays, though it looks like a pin" decides and "How a deletion is checked" reports.
  - Added: - [ ] [[f.2]] Cut the remaining fixed wording in `Salon.Core.Tests`, `StepRulesTests` included, and `Salon.Tools.Mcp.Tests`, and in `DeskNotesStandingTests`, `OwnerNewsTests` and `DriverTests` of `Salon.Engine.Tests`, as step f says.
  - Added: - [ ] [[f.3]] Cut the remaining fixed wording, as step f says, in the role texts, usage lines, owner standing text, plan workflow, tool list, conflict and territory refusal tests of `Salon.Engine.Tests`, and the first-turn and second-server tests of `Salon.Host.Tests`.
  - Added: - [ ] [[f.4]] Cut fixed wording, as step f says, in `PlanBudgetTests`, `PlanChangeTests`, `PlanSummaryTests`, `DeskRoomTests`, `EscalationTests` and `Salon.Providers.ClaudeCode.Tests`.
  - Added: - [ ] [[f.5]] Cut the remaining fixed wording, as step f says, in the other files of `Salon.Engine.Tests` and `Salon.Host.Tests` not done by f.1 to f.3.
  - Added: - [ ] [[g.1]] Cut written-form, template-shape, removed-thing and as-before tests of constants and shape in the Core, Engine and Host tests, delete the empty test file and mark the SALON_LIVE tests live.
  - Added: - [ ] [[g.2]] Judge the remaining tests of constants and shape outside the page, in Providers.ClaudeCode, Tools.Mcp and what is left of Core, Engine and Host, and run the changed process classes.
  - Added: - [ ] [[k.1]] **Move the Desk engine tests off git.** `NamingTests`, `AssembledStartTests`, `CannotDoTests`, `DeleteToolTests`, `LimitDrivingTests`, `ProviderLimitDrivingTests` and the Desk and dispatch classes run on `SimulatedTestRepo` in the first tier with the same assertions.
  - Added: - [ ] [[k.2]] Move off git, as k says, the engine tests that use `TestRepo` outside `CheckQueueTests`, `ToolQueueTests`, `ToolsTests` and `CatalogueTests`, each test or class that stays on `TestRepo` saying why above its `process` mark, and report as "How a deletion is checked" says.
  - Added: - [ ] [[k.3]] Move off git the same way `CheckQueueTests`, `ToolQueueTests`, `ToolsTests` and the movable tests of `CatalogueTests`, each test or class that stays on `TestRepo` saying why above its `process` mark, and report as "How a deletion is checked" says, with the first tier's time before and after.
  - Added: - [ ] [[m.1]] Move the Desk feed, Desk wake, Desk notes and folder task feed tests of `tests/Salon.Host.Tests` to the simulation and the first tier.
  - Added: - [ ] [[m.2]] Move the other host tests that need git only as a fixture to the simulation and the first tier, say where the host cannot be given the simulation, in which case the tests stay, and report as "How a deletion is checked" says.
  - Added: - [ ] [[m.3]] {after m.2} Take the `process` mark off the host tests that start nothing, say why above the `process` mark of each class or test of `tests/Salon.Host.Tests` that still uses `TestRepo`, and report as "How a deletion is checked" says.
  - Added: - [ ] [[n.1]] Cut the page's named tests of removed things, the source scans and wording tests found by name, and the speed bounds in `MarkdownTests`, with the report
  - Added: - [ ] [[n.2]] {after n.1} Judge the tests found by searching for removed things and "renders as it did", by name and by what they assert is absent, and cut or rewrite them with "What stays" deciding, with the report
  - Added: - [ ] [[n.3]] {after n.1} In tests/Salon.UI.Tests, files AddressUiTests to FrictionPageTests by name, cut or rewrite the remaining tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed and of "renders as it did", with "What stays" deciding and a page state with a branch keeping a test of what is offered, with the report
  - Added: - [ ] [[n.4]] {after n.1} Do the same for the files of tests/Salon.UI.Tests from GivenUpUiTests to OutlineTests by name, and PageTests, PlanColumnTests, ProposalViewTests, RepositoryTests and SidebarTests, without the Markdown and Mock files, with the report
  - Added: - [ ] [[n.5]] {after n.1} Do the same for the Markdown and Mock files and the other files of tests/Salon.UI.Tests from PlanOutlineTests to WorldSessionTests by name, with the report
  - Budget: 6000000 weighted tokens more, 19750000 in all.
- 2026-12-11T12:35:35Z change 5 proposed: Budget used up (20.91M of 20.63M); r.10, r.11, s and the final gate remain, and recent sweep tasks cost 0.3–0.8M each, so 6M allows for further splits and mends.
  - Added: - [ ] [[f.1]] **Cut Desk and prompt wording.** In `AssemblyTests`, `DeskTests`, `DeskWritesTests`, `DeskFrictionTests`, `PlanStepTextsTests`, `PlanWorkflowTests`, `PromptTests`, `StepStandingTests` and `TextsTests` of `Salon.Core.Tests`, a test whose subject is a text salon wrote and nothing reads is removed, and one with computed behaviour as well is rewritten to the headings' presence and the supplied values, as "What stays, though it looks like a pin" decides and "How a deletion is checked" reports.
  - Added: - [ ] [[f.2]] Cut the remaining fixed wording in `Salon.Core.Tests`, `StepRulesTests` included, and `Salon.Tools.Mcp.Tests`, and in `DeskNotesStandingTests`, `OwnerNewsTests` and `DriverTests` of `Salon.Engine.Tests`, as step f says.
  - Added: - [ ] [[f.3]] Cut the remaining fixed wording, as step f says, in the role texts, usage lines, owner standing text, plan workflow, tool list, conflict and territory refusal tests of `Salon.Engine.Tests`, and the first-turn and second-server tests of `Salon.Host.Tests`.
  - Added: - [ ] [[f.4]] Cut fixed wording, as step f says, in `PlanBudgetTests`, `PlanChangeTests`, `PlanSummaryTests`, `DeskRoomTests`, `EscalationTests` and `Salon.Providers.ClaudeCode.Tests`.
  - Added: - [ ] [[f.5]] Cut the remaining fixed wording, as step f says, in the other files of `Salon.Engine.Tests` and `Salon.Host.Tests` not done by f.1 to f.3.
  - Added: - [ ] [[g.1]] Cut written-form, template-shape, removed-thing and as-before tests of constants and shape in the Core, Engine and Host tests, delete the empty test file and mark the SALON_LIVE tests live.
  - Added: - [ ] [[g.2]] Judge the remaining tests of constants and shape outside the page, in Providers.ClaudeCode, Tools.Mcp and what is left of Core, Engine and Host, and run the changed process classes.
  - Added: - [ ] [[k.1]] **Move the Desk engine tests off git.** `NamingTests`, `AssembledStartTests`, `CannotDoTests`, `DeleteToolTests`, `LimitDrivingTests`, `ProviderLimitDrivingTests` and the Desk and dispatch classes run on `SimulatedTestRepo` in the first tier with the same assertions.
  - Added: - [ ] [[k.2]] Move off git, as k says, the engine tests that use `TestRepo` outside `CheckQueueTests`, `ToolQueueTests`, `ToolsTests` and `CatalogueTests`, each test or class that stays on `TestRepo` saying why above its `process` mark, and report as "How a deletion is checked" says.
  - Added: - [ ] [[k.3]] Move off git the same way `CheckQueueTests`, `ToolQueueTests`, `ToolsTests` and the movable tests of `CatalogueTests`, each test or class that stays on `TestRepo` saying why above its `process` mark, and report as "How a deletion is checked" says, with the first tier's time before and after.
  - Added: - [ ] [[m.1]] Move the Desk feed, Desk wake, Desk notes and folder task feed tests of `tests/Salon.Host.Tests` to the simulation and the first tier.
  - Added: - [ ] [[m.2]] Move the other host tests that need git only as a fixture to the simulation and the first tier, say where the host cannot be given the simulation, in which case the tests stay, and report as "How a deletion is checked" says.
  - Added: - [ ] [[m.3]] {after m.2} Take the `process` mark off the host tests that start nothing, say why above the `process` mark of each class or test of `tests/Salon.Host.Tests` that still uses `TestRepo`, and report as "How a deletion is checked" says.
  - Added: - [ ] [[n.1]] Cut the page's named tests of removed things, the source scans and wording tests found by name, and the speed bounds in `MarkdownTests`, with the report
  - Added: - [ ] [[n.2]] {after n.1} Judge the tests found by searching for removed things and "renders as it did", by name and by what they assert is absent, and cut or rewrite them with "What stays" deciding, with the report
  - Added: - [ ] [[n.3]] {after n.1} In tests/Salon.UI.Tests, files AddressUiTests to FrictionPageTests by name, cut or rewrite the remaining tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed and of "renders as it did", with "What stays" deciding and a page state with a branch keeping a test of what is offered, with the report
  - Added: - [ ] [[n.4]] {after n.1} Do the same for the files of tests/Salon.UI.Tests from GivenUpUiTests to OutlineTests by name, and PageTests, PlanColumnTests, ProposalViewTests, RepositoryTests and SidebarTests, without the Markdown and Mock files, with the report
  - Added: - [ ] [[n.5]] {after n.1} Do the same for the Markdown and Mock files and the other files of tests/Salon.UI.Tests from PlanOutlineTests to WorldSessionTests by name, with the report
  - Added: - [ ] [[r.1]] `MarkdownTextTests` is merged into `MarkdownTests`, and the markup assertions left in `HostTests.cs` are judged as in SAL-PL-21q.
  - Added: - [ ] [[r.2]] `PlaneSecondPassTests`, `PlaneThirdPassTests`, `BarAndArchiveFixTests` and `NamedTaskAndDeskFixTests` give what is new in them to the file of the thing tested.
  - Added: - [ ] [[r.3]] The contract suite is merged by member with every promise still asserted.
  - Added: - [ ] [[r.4]] `Desk.StandingOf`'s strings are asserted once.
  - Added: - [ ] [[r.6]] Every other fact asserted in several files is asserted once.
  - Added: - [ ] [[r.5]] In `Salon.Providers.ClaudeCode.Tests` and `Salon.Tools.Mcp.Tests`, a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged; the step reports as "How a deletion is checked" says.
  - Added: - [ ] [[r.7]] In `Salon.Host.Tests`, a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged; the step reports as "How a deletion is checked" says.
  - Added: - [ ] [[r.8]] In `Salon.Core.Tests`, a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged; the step reports as "How a deletion is checked" says.
  - Added: - [ ] [[r.9]] In `Salon.UI.Tests`, the files `PlaneLayoutTests`, `PlaneSceneTests`, `PlaneTests` (its plan tests), `PlaneStepOutTests`, `PlaneFollowTests` and `PlaneStableLayoutTests`: a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged.
  - Added: - [ ] [[r.10]] In `Salon.UI.Tests`, the files named `Plane*` not named in the first part, and `PlaneTests` outside `PlaneWithAPlanTests`: remove a test a broader one would catch and merge tests of one behaviour over one setup.
  - Added: - [ ] [[r.12]] The same in every test file of `Salon.UI.Tests` whose name does not begin `Plane` (`AddressUiTests.cs` to `WorldSessionTests.cs`, `PlanColumnTests`, `PlanOutlineTests` and `PlanOwnerTests` among them); none is swept yet.
  - Added: - [ ] [[r.11]] The same in `Salon.Engine.Tests` (`Scripts` included), none of it yet swept.
  - Budget: 6000000 weighted tokens more, 26625000 in all.
- 2026-12-11T13:03:20Z change 5: approved by cowtrix.
- 2026-12-11T15:38:15Z change 6 proposed: Ahead of a stall: by my estimate under 2M of the last 6M is left, while r.17 (about 55 Engine files plus Scripts, likely several passes) and s (theory rows across all tests) remain.
  - Changed r.12, which was: - [ ] [[r.12]] The same in every test file of `Salon.UI.Tests` whose name does not begin `Plane` (`AddressUiTests.cs` to `WorldSessionTests.cs`, `PlanColumnTests`, `PlanOutlineTests` and `PlanOwnerTests` among them); none is swept yet.
  - and would be: - [ ] [[r.12]] Duplicates removed and merged in `Salon.UI.Tests` for Archive, Bar, Chat, ChatState, ColumnCrumbs, CommandBar, CommandReportUi, Command, ConversationModel, DeclinedUi, Direction, FrictionPage, GivenUpUi, Layer, LongText and ProposalView tests
  - Added: - [ ] [[r.13]] The same in the `Salon.UI.Tests` files not yet swept: AddressUi, ChangeSign, DeskNotesPanel, Folder, GrantedStepDetail, Icon, InterveningUi, LimitUi, MachineBlock, MainLayout, Markdown, MergeNode, MergeUi, Mock, OneChat, OneTaskStep, Outline, Page, PlanColumn, PlanOutline, PlanOwner, QueuedStepDetail, Repository, Scope, SendBackAndFind, SentMoveUi, Sidebar, SkinContract, StopTask, StructuredTip, TaskGraphGeometry, TaskQuestionsUi, Tooltip, TurnFigures, UnchangedPassPage, UsageMeter, UsagePage, WaitsInside, WeightedBudgetUi, WorldColumn, WorldFrame, WorldSession
  - Changed r.11, which was: - [ ] [[r.11]] The same in `Salon.Engine.Tests` (`Scripts` included), none of it yet swept.
  - and would be: - [ ] [[r.11]] In the `Catalogue*`, `Repository*`, `StepMark*`, `ArchivedTasks`, `TaskArchive*`, `SpendingLimit*` and `DeskNote*` test files of `Salon.Engine.Tests`, a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged.
  - Added: - [ ] [[r.14]] {after r.13} The same in these files of `Salon.Engine.Tests`: ApprovedPlanRulesTests, AssembledStartTests, CannotDoTests, CheckRerunTests, CheckStepRerunTests, CheckTurnTests, ClaimWarningsTests, CommandReportWordingTests, CommandRunnerSeamTests, CommandRunsTests, CommitCommandTests, CommitLinesTests, DeclineAndTagTests, DeleteToolTests, DescribeChangeRunTests, DeskEscalationTests, DeskFrictionReadingTests, DeskGateTests, DeskMergedInLastCommitTests, DeskRepositoryStateToolTests, DocsWorkflowTests, FrictionListTests, FrictionSummaryTests, HumanMovesSummaryTests, KeptReplyTests, LimitResetTests, MergeBackTests and NoAnswerTests.
  - Added: - [ ] [[r.15]] {after r.13} The same in FetchToolTests, WebFetcherTests, LookToolTests, PageLookerTests, HeadlessBrowserTests, StopTaskTests, StoppedAtItsTimeTests, RetryAfterTests, RetryWaitTests, StandingChangeTests, UpToDateTests, RunningTasksTests, StepFilesTests, StepLibraryTemplateTests, ReportToolTests, ReportFrictionRunTests, RecordedReplyTests, RightsGrantDriverTests, RightsGrantSummaryTests and RightsTests.
  - Added: - [ ] [[r.16]] {after r.13} The same in these files of Salon.Engine.Tests: ConversationArchitectureTests, ConversationHostChecksTests, ConversationHostRunTests, ConversationRefusalTests, DeskRoomTests, DeskRoomWritesTests, DeskTurnRulesTests, OwnerMendTests, OwnerNewsTests, OwnerRoomTests, PlanApprovalTests, PlanBudgetTests, PlanBuildingTests, PlanCarryTests, PlanGateMovesTests, PlanLandingTests, PlanMovesTests, PlanRewritingTests, PlanSchedulerTests, PlanSummaryTests and PlanTaskTests.
  - Added: - [ ] [[r.17]] {after r.13} The same in the files of Salon.Engine.Tests not yet swept: AddressEngineTests, CheckQueueGitTests, CheckQueueTests, DriverSourceControlSeamTests, DriverTests, EndToEndOnGitTests, EscalationTests, GitSourceControlTests, HardeningTests, InterveningTests, LimitDrivingTests, MergeSafetyTests, NamingTests, PartsTests, PlanAddressStartTests, PlanAddressingTests, PlanBehindLogTests, PlanChangeTests, PlanChecksBegunTests, PlanChecksHeldTests, PlanChecksStoppedTests, PlanConflictTests, PlanDeclineTests, PlanFinishingTests, PlanMarkDoneTests, PlanNoteTests, PlanPricingTests, PlanRecheckTests, PlanShowTests, PlanTerritoryCheckTests, PlanTerritoryTests, PlanTerritoryWriteTests, PlanTickConflictTests, PlanWorkflowTests, PromptAndScratchTests, ProviderLimitDrivingTests, QuestionWaitTests, ReadingTests, RecordsTests, ResourceQueueTests, ResumeTests, ReviewFixTests, SimulatedScenarioTests, SimulatedVersusGitTests, StalledTaskTests, StoppedCheckTests, SummaryAndCliTests, TaskBudgetTests, ToolProcessTests, ToolQueueGitTests, ToolQueueTests, ToolsGitTests, ToolsTests, UnchangedPassStoreTests and every test file in Scripts.
  - Budget: 5000000 weighted tokens more, 33687500 in all.

## Escalations

- The landing's check `process` failed on the plan's branch at 3310c6cfdff2. No gate is shown until the checks pass, on the branch once it has moved or on that commit run again. Where it failed for nothing in the code, running it again on that commit is the user's to do, with `salon plan recheck SAL-PL-21`, and you have no tool for it. If a change to the plan's files would mend it, call `mend` with what the mend's task is to be told. You may do that only so often.
  It went as far as the user.
  The plan's owner ended its turn with nothing done about it and nothing said of it, so it went up by itself.
  The Desk passed it up, saying: "The failure at 3310c6c (PageTimingTests) is already mended by SAL-TK-268, merged into sal/pl-21: no recheck of 3310c6c needed, wait for gate x. Note main still lacks that task's NuGet pin (NU1903), so new tasks from main likely fail build until SAL-PL-21 lands."
- The plan has used 11083894 weighted tokens of its budget of 11000000: 10115442 by its tasks and 968452 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, with `salon plan budget`, and you have no tool for it.
  It went as far as the Desk.
  The plan's owner ended its turn with nothing done about it and nothing said of it, so it went up by itself.
- The plan has used 14030134 weighted tokens of its budget of 13750000: 13021134 by its tasks and 1009000 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, with `salon plan budget`, and you have no tool for it.
  It went as far as the user.
  The plan's owner ended its turn with nothing done about it and nothing said of it, so it went up by itself.
  The Desk passed it up, saying: "Used 14.03M of 13.75M; my one top-up is spent. Left: m (rest), u, v, w, r (large), s and your gate t. I estimate 3.5M more: `salon plan budget SAL-PL-21 3500000`. The cost is mostly the work itself, plus some salon waste: retried steps can't see earlier attempts' reports (SAL-TK-298, 300)."
- The plan has used 20924469 weighted tokens of its budget of 20625000: 19626619 by its tasks and 1297850 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, with `salon plan budget`, and you have no tool for it.
  It went as far as the user.
  The plan's owner ended its turn with nothing done about it and nothing said of it, so it went up by itself.
  The Desk passed it up, saying: "Used 20.9M of 20.6M. I'd stop the dedup here: ask the owner to drop the rest of r and all of s, so only gate t is left, then add about 1M (`salon plan budget SAL-PL-21 1000000`). SAL-TK-325 and 326 each removed few tests, and 139 Engine files are still unswept. Finishing could take 6M or more."
- Task `SAL-TK-326` (Merge duplicate engine tests): escalated. It stopped at step `review`, which gave as its reason: "Its work conflicts with sal/pl-21 in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md. The plan's document cannot be written as the branch has it with the task's ticks and splits made again: Part r.13 was written on both sides. It may be merged by hand: merge sal/pl-21 into sal/tk-326 in o…" It changed 12 files, among them docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md, tests/Salon.Engine.Tests/ArchivedTasksTests.cs, tests/Salon.Engine.Tests/CatalogueMarkTests.cs, tests/Salon.Engine.Tests/CatalogueSimulatedTests.cs, tests/Salon.Engine.Tests/CatalogueTests.cs, tests/Salon.Engine.Tests/DeskNoteToolTests.cs. It used 761901 weighted tokens.
  It went as far as the user.
  The plan's owner passed it up, saying: "Second plan-doc clash: its new part is numbered r.13, which SAL-TK-327 also used. Its agent can't read sal/pl-21 and part numbers come from its own copy, so retrying is unlikely to help. Merge sal/pl-21 into sal/tk-326 by hand: keep the branch's document, mark r.11 as done by SAL-TK-326 only for what it swept, number its remainder r.14, keep its test changes."
  The Desk passed it up, saying: "Merge sal/pl-21 into sal/tk-326 by hand: keep the branch's plan document, add the task's ticked r.11 line and its r.13 line renumbered r.14, then `salon update` and `salon retry`. Salon fault: a split numbers new parts from the task's own copy, so side-by-side tasks on one step collide. Until it's fixed, have the owner run the rest of r one task at a time."

## Budget

26,218,885 of 28,687,500 weighted tokens used: 24,722,647 by its tasks, 1,496,238 by its owner's turns.
- Approved with 11,000,000 weighted tokens by cowtrix.
- 2,750,000 weighted tokens added by the Desk.
- 6,875,000 weighted tokens added by cowtrix.
- 2,062,500 weighted tokens added by cowtrix.
- 6,000,000 weighted tokens added with change 5.

## Friction

- The checks for the landing at gate x were stopped: the branch moved from 73ab6b4964a1 to 3310c6cfdff2.
- An approval of the landing at gate x was withdrawn.
- The check 'process' failed for the landing at gate x.
- The checks for the landing at gate x were stopped: the branch moved from 20bd47182379 to dba3255eb99a.
- The check 'process' failed, then passed unchanged, at dba3255: run again were Salon.Host.Tests.UsageHostTests.The_server_serves_the_usage_page_with_what_a_task_spent_and_the_limit_with_a_way_to_allow_more alone.
- The budget was added to by the Desk.
- main conflicted with the plan's branch in tests/Salon.Core.Tests/AssemblyTests.cs, tests/Salon.Core.Tests/DeskTests.cs, tests/Salon.Core.Tests/PlanScheduleTests.cs, tests/Salon.Core.Tests/PlanWorkflowTests.cs, tests/Salon.Core.Tests/QuestionRoundTests.cs, tests/Salon.Core.Tests/ReportFrictionTests.cs, tests/Salon.Core.Tests/StepRulesTests.cs, tests/Salon.Core.Tests/StepStandingTests.cs, tests/Salon.Core.Tests/TextsTests.cs, tests/Salon.Engine.Tests/DeskNotesStandingTests.cs, tests/Salon.Engine.Tests/OwnerNewsTests.cs, tests/Salon.Engine.Tests/OwnerRoomTests.cs, tests/Salon.Engine.Tests/PlanGateMovesTests.cs, tests/Salon.Engine.Tests/PlanWorkflowTests.cs, tests/Salon.Engine.Tests/QuestionAnswerTests.cs.
- main conflicted with the plan's branch in tests/Salon.Host.Tests/ServeTests.cs, tests/Salon.UI.Tests/MockTests.cs.
- The budget was added to.
- The budget was added to.

By task, as each task's log shows it:

- SAL-TK-254: review finding 1.
- SAL-TK-255: review finding 1.
- SAL-TK-256: broke off 1, nothing new 1, review finding 1.
- SAL-TK-259: refused 1, waited 1, review finding 1.
- SAL-TK-260: nothing new 1, review finding 1.
- SAL-TK-268: review finding 1, said 1.
- SAL-TK-283: refused 1, broke off 1, waited 1, review finding 1.
- SAL-TK-284: waited 1, review finding 1, said 1.
- SAL-TK-286: waited 1, review finding 1.
- SAL-TK-287: waited 1, review finding 1.
- SAL-TK-288: broke off 2, waited 1, review finding 1, said 1.
- SAL-TK-290: nothing new 1, waited 1, review finding 1.
- SAL-TK-292: refused 2, broke off 5, went round 3, nothing new 3, waited 2, stopped 2, review finding 1, said 2.
- SAL-TK-294: waited 1, review finding 1, said 1.
- SAL-TK-296: waited 1, review finding 1.
- SAL-TK-298: refused 1, went round 3, nothing new 3, waited 2, stopped 1, review finding 1, said 4.
- SAL-TK-299: waited 1, review finding 1.
- SAL-TK-300: broke off 1, nothing new 1, waited 1, review finding 1, said 1.
- SAL-TK-302: review finding 1.
- SAL-TK-304: nothing new 1, waited 1, stopped 1, review finding 1.
- SAL-TK-305: refused 1, review finding 1.
- SAL-TK-306: broke off 1, review finding 1.
- SAL-TK-308: review finding 1.
- SAL-TK-309: nothing new 1, review finding 1.
- SAL-TK-310: review finding 1.
- SAL-TK-311: refused 1, review finding 1.
- SAL-TK-312: waited 1, stopped 1, review finding 1.
- SAL-TK-313: refused 1, broke off 2, review finding 1.
- SAL-TK-314: broke off 2, review finding 1, said 1.
- SAL-TK-315: review finding 1.
- SAL-TK-316: refused 1, nothing new 1, review finding 1.
- SAL-TK-317: nothing new 1, review finding 1.
- SAL-TK-318: waited 1, review finding 1.
- SAL-TK-319: broke off 5, nothing new 1, waited 1, review finding 2, said 1.
- SAL-TK-320: waited 1, review finding 1.
- SAL-TK-321: nothing new 1, waited 1, review finding 2, said 1.
- SAL-TK-322: review finding 1.
- SAL-TK-323: refused 1, review finding 1.
- SAL-TK-324: review finding 1.
- SAL-TK-325: review finding 1.
- SAL-TK-326: refused 1, waited 4, stopped 4, review finding 3, said 1.
- SAL-TK-327: review finding 1.
- SAL-TK-330: nothing new 1, waited 1, review finding 2, said 1.
- SAL-TK-335: waited 1, review finding 1.
- SAL-TK-337: review finding 1.
- SAL-TK-339: review finding 1.
- SAL-TK-341: review finding 1.
- SAL-TK-342: broke off 1, review finding 1.
- SAL-TK-343: refused 2, broke off 2, nothing new 1, review finding 1.

Said by agents, in their own words:

- SAL-TK-268 implement attempt 1:
  > A new NuGet advisory (NU1903, Microsoft.Extensions.Validation 10.0.13 via bunit) failed build and test in a fresh worktree, in code the task did not touch. fetch was denied, so finding the patched version took trial builds. Every other branch will hit this until main pins 10.0.16.
- SAL-TK-284 implement attempt 1:
  > `build` waited in the machine's queue for about 20 minutes over several calls (each said "likely in under a minute"), then ran in 5s; `test` calls ran meanwhile. Much of a 30-minute step went on it. A truthful estimate, or letting an up-to-date build skip the queue, would have spared it.
- SAL-TK-288 implement attempt 1:
  > The test tool queued for over 10 minutes ("5 of 5 in line") and a selection of three process classes was stopped at the 10-minute call limit. With a 30-minute step this left most of the cut undone. A longer step budget when queued, or queue time not counting against it, would have spared it.
- SAL-TK-292 implement attempt 1:
  > The `build`/`test` queue for memory and processors held my step for over 35 minutes at "3 of 4 in line", each call saying the turn was likely in under a minute. It cost most of the step's time just waiting to verify a few test-only edits. A truthful estimate, or a build that could go ahead sooner, would have spared it.
- SAL-TK-292 implement attempt 2:
  > Resumed attempt of SAL-TK-292: no tool showed what the stopped attempt had changed, so its removals could not be listed. `test` waited over 15 minutes for the machine and never started, using about half of the 30-minute step. A diff or note of the earlier attempt, and queue time not counting against the step, would have spared it.
- SAL-TK-294 implement attempt 1:
  > A rebuild after comment-only edits waited over 10 minutes in the machine's queue before running 7 seconds, in a step limited to 30 minutes. Cost: about 10 minutes idle and three extra build calls. A shorter queue, or letting a small incremental build go ahead, would have spared it.
- SAL-TK-298 implement attempt 1:
  > The `test` tool queued for the machine's memory and processors for over 10 minutes (two calls of about 5 minutes each) before a 3-minute run, out of a 30-minute step limit. Not counting queue time against the step, or showing the wait before starting, would have spared it.
- SAL-TK-298 implement attempt 2:
  > A retry after review couldn't read attempt 1's last message or the files as they were before it (no shell, no diff tool), so the required list of removed tests and the before counts could not be rebuilt. Giving a retry the previous attempt's final message and the task's diff would have spared this.
- SAL-TK-298 implement attempt 3:
  > A retried step with no shell cannot see the earlier attempts' diff or last messages, yet must report every test removed and counts before the change. Attempt 3 of SAL-TK-298 could not rebuild that list. Giving a retry the branch's diff, or the earlier attempts' results, would have spared it.
- SAL-TK-298 implement attempt 5:
  > A retried implement attempt was asked for the full deletion report but is given neither the earlier attempts' last messages nor a way to read the files before the step's commits (no shell or git; the main checkout is refused). The list of removed tests and the "before" counts could not be rebuilt. Giving a retry the earlier results, or a tool that shows the step's diff from its base, would have spared it.
- SAL-TK-300 implement attempt 3:
  > A retried step gets the review's findings but not the earlier attempts' last messages or diff, and has no shell. SAL-TK-300 had to end with a deletion report (every removed test, counts before and after), which attempt 3 could not rebuild. Giving the retry the previous message, or a read-only diff against the task's base, would have spared it.
- SAL-TK-314 implement attempt 1:
  > The step asked for HostTests' time before the change, but the class (a git setup per case) did not finish within the 10-minute tool call limit, twice. About 20 of the step's 30 minutes went on it and no figure came of it. A longer limit for process classes, or the time given in the brief, would have spared it.
- SAL-TK-319 implement attempt 1:
  > `test` with select ["GitSourceControlTests"] was cut off at 600 s: the 74 git tests take about 9 min, and the call goes on through every other test project with no match. The Core result was still printed, but the exit code was lost. Running only the projects that can match, or a longer limit for the process tier, would spare it.
- SAL-TK-321 implement attempt 2:
  > A rerun of `implement` to mend a merge conflict could not see the earlier attempt's last message or its diff (no git, task records not in the worktree), so the required list of removed and merged tests and the "before" counts could not be given again. Handing the rerun the earlier result, or a tool for the task's diff, would have spared it.
- SAL-TK-326 implement attempt 2:
  > A retry note said to take in the plan branch's document, which conflicted, then redo plan_step. The worktree still held the task's own document, and no tool reads the plan branch, so the note could not be followed and the attempt ended with cannot_do. Updating the task from the branch before the retry, or putting the branch's copy in the worktree, would have spared it.
- SAL-TK-330 implement attempt 2:
  > A second implement attempt, sent to mend a merge conflict, cannot read the first attempt's last message and has no git. The task asks the last message to list every removed and merged test with before-counts, which this attempt could not rebuild. Giving the mending attempt the earlier result, or the step's diff, would spare it.
