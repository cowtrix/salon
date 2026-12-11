# Tests that earn their place

A rule on what to test, then a cut of salon's tests to those that meet it. The person, 2026-12-05:
"We've grown our test load considerably but I want us to review how we choose what to test. Things
like 'pinning tests' are worse than worthless. We should test things that have a decent probability
of breaking for a user, not just restate the facts of the project via a test framework. Let's do
some research into good questions to ask for a test to determine if it is actually needed, then
apply that research to the project."

Territory: src/**, tests/**, AGENTS.md, docs/salon/plans/test_tiers_plan.md

## What is there already

Read on 2026-12-05. Nothing was built or run.

- **What agents are told.** `src/Salon.Core/Texts/plan.md` asks each step to say "which tests cover
  it". In `src/Salon.Core/StepLibrary.cs` the role `implement` is "Implement the task." and `review`
  is "Review the change against the task. Succeed only if it is correct and complete." Neither says
  anything of tests, and neither does `Texts/review-plan.md`. `AGENTS.md` says how to name and tier a
  test, and not when to write none. `docs/salon/design.md` quotes none of these words.
- **Two repositories for tests.** `tests/Salon.Engine.Tests/TestRepo.cs` starts `git`.
  `SimulatedTestRepo` (three files beside it) uses `SimulatedSourceControl` and starts nothing.
  `SimulatedChecks` and `TableCommandRunner` answer checks without a process.
- **The simulation.** `src/Salon.SourceControl.Simulated` implements the contract's `MergeCommits`
  and `MergeMarked` (merges with nothing checked out), `Conflicts`, `Merge`, and working copies as
  real folders. `Store.MergeTrees` merges by whole file, so two changes to different lines of one file
  conflict, where git merges them. `Store.Diff` writes its own diff form. Files are held as text.
  `IgnoreRules` knows one top-level `.gitignore` without `!` rules. Links, hooks, signing and
  autostash are not simulated.
- **What holds the simulation to git.**
  `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs` runs once on the simulation
  (first tier) and once on git (`process`). `tests/Salon.Engine.Tests/SimulatedVersusGitTests.cs` has
  three tests.
- **Starting git.** `new TestRepo(` occurs 310 times in 45 files under `tests/`.
  `TestTierTests` (`tests/Salon.Core.Tests`) finds process starters by text, among them
  `new Driver(` and `new TaskArchive(`. `SimulatedTestRepoDrivers` makes a driver through an
  extension that the scan does not take for a starter.
- **The earlier plan for tiers.** `docs/salon/plans/test_tiers_plan.md`, which `AGENTS.md` points to
  for how the tiers work, has five unticked steps in section D: D1 and D2 move engine and host tests
  off git, D3 lists in that plan each class that stays in `process` with its reason, D4 sets the
  process tier's ceiling of threads by measuring, and D5 has the scan stop letting `TestRepo` through
  by name, so that only the contract suite and the end-to-end tests use real git. A search found no
  `xunit.runner.json` in the repository.
- **The slow tier.** `InstalledSalon` is an `IClassFixture` of both `InstallTests` and
  `InstallSourceInstalledTests`, so it installs twice. In `InstallTests`,
  `A_commit_that_does_not_build_changes_nothing` builds a commit that fails to compile,
  `A_commit_that_builds_and_fails_its_checks_changes_nothing_and_leaves_nothing` builds another, and
  `An_install_goes_through_while_the_machines_server_runs_and_its_check_leaves_the_servers_files_alone`
  and `A_version_folder_without_its_marker_is_built_again_and_no_other_install_runs_meanwhile` each
  delete the marker and build again. `PublishedBuildTests` publishes once more. That is seven builds.
- **Timing assertions** are in `CatalogueMarkTests` (`A_mint_and_its_commit_are_quick_and_this_is_measured`,
  20 mints, mean under 2 s), `CatalogueTests` (5 s), `ToolProcessTests` (30, 30 and 15 s),
  `PlanSchedulerTests` (5 s), `ConversationHostChecksTests`, `RunningTasksTests`, `ToolQueueTests`,
  `ProviderTests` (2 to 30 s), `TwoDriverQueueTests` (gaps of 1.5 s), the host's `DeskTests` (a lower
  bound) and, in the first tier, `MarkdownTests` (4 s and 1.5 s).
- **The skin seam.** `SkinSeamTests` (in `tests/Salon.UI.Tests/SkinContractTests.cs`) refuses a list
  of words in `src/Salon.UI` outside `Plane/`. Code outside using plain coordinates would pass.
  A search found `Salon.UI.Plane` named outside `Plane/` only in `Pages/PlanePage.razor`.
- **Scripts.** `tests/Salon.Engine.Tests/Scripts/` runs scripts in a browser (SAL-PL-16). The
  research behind this plan found no test there that runs `chat.js` or `tooltip.js`, and found
  tests in `ChatTests.cs` that quote `chat.js`.
- **The research** is `research_notes/Testing/what_to_test.md`, not committed when this was written,
  so tasks may not see it. What they need of it is below. Its counts of tests to cut or move are
  estimates from samples, and many files were judged by test names alone. No step relies on one.

## The ten questions

Asked of one test, in order, from the test and the code under it. Question 4 overrides 1 to 3.

1. Can the test fail while the code compiles, other than by someone editing the very value it
   asserts? If not, delete.
2. If it failed, would a user have met a fault? A user is the person at the page or command line, an
   agent given salon's texts and tools, or another salon build reading the same files. If not, delete.
3. Is the expected value a copy of what the code holds, so that each intended edit is made twice?
   If so, delete.
4. Does something outside the code under test depend on the exact value: a parser, a file or log
   another build reads, a tool's schema, a script's selector, an invariant `AGENTS.md` names with its
   test? If so, keep, and say in the test what depends on it.
5. Was the expected value taken from running the code, not from what was asked? If so, and no
   rewrite under way needs it, delete.
6. Would a broader test fail for the same fault? If so, delete the narrower, or merge.
7. Does it assert structure (a private member, a class name, nesting, call order, source text) and
   not what a user sees or does? Rewrite to the outcome, or delete where the outcome is held.
8. Is what it asserts a fake, a fixture or a made-up scene? Delete, unless one suite runs against
   the double and the real thing both, or the test stops a fixture passing for nothing.
9. Does each theory row reach a branch or boundary of its own? If not, keep one row for each.
10. Is it in the cheapest tier that can show the fault? If not, move it, or share its fixture.

## What stays, though it looks like a pin

- Computed text: a test that fails only if a branch, limit, escape, quotation, fence or the presence
  of a section is wrong. Where one test has this and copied sentences, keep headings' presence and
  the values the test supplied, and drop salon's sentences.
- Formats read across builds: event discriminators, old log lines, `catalogue.json`, `task.lock`,
  `task.owner`, the provider's stream, tool names and parameters over MCP (not descriptions),
  `Serialize(Workflow)`.
- Strings code reads back: `Desk.StandingOf` (kept once), the lines `CheckOutput` adds, conversation
  marks such as `[Salon]`, `driving <id>`, `listening on …`, the `by-model:` line and the approved
  summary, the exact command line given to Claude Code (one per shape), commit kinds, protected
  paths, exit codes, commands the page tells the person to type (one theory), "Waiting on you" while
  `WorldColumn.razor` compares a label with it.
- Markup a script, stylesheet rule or screen reader depends on: `data-enter-sends`, `data-bar-open`,
  `data-bar-close`, `textarea.bar-input`, `.plane`'s class not rewritten, `data-passage`,
  `aria-activedescendant`, `aria-pressed`, `role="alert"`. A class used only to find an element.
- Rules computed over the stylesheet, such as contrast and reduced motion. What a component asks of
  its script. Scripts run in a browser. The page acted on. A page state with a branch under it.
- A default a person relies on unwritten, beside its range check, and a boundary tried on both sides.
- Tables where each row is a different way in: `WebFetcherTests`' address bypasses,
  `ToolCommandTests`' quoting, `MarkdownTests`' hostile markup.
- Every test `AGENTS.md` names for an invariant, and each scan's check that it found its files.

## How a deletion is checked

Each step that removes, merges, rewrites or moves tests ends its last message with:

- every test removed, by file and name, with the number of the question that removed it, and, where
  the fault it caught can still happen, the name of the test that now catches it. Where none does,
  the step keeps the test, rewrites it or writes the stand-in first;
- every test merged, with the test that took its assertions;
- counts before and after, by tier (first, `process`, `slow`, `live`): `[Fact]` and `[Theory]`
  methods and `[InlineData]` rows, counted by searching the source, and the first tier's total from
  the `test` tool. Contract tests are counted in both tiers they run in.

The reviewer fails a deletion the list leaves out, opens each named stand-in and holds it to the
fault, and fails a deletion that "What stays, though it looks like a pin" covers. A step runs the
changed `process` or `slow` classes through the `test` tool's selection, since a task's check runs
only the first tier. No new command is added to count.

## The words

For `AGENTS.md`, a section "What to test" after "Build and test":

> Test what a user could meet broken: the person at the page or the command line, an agent given
> salon's texts and tools, another build reading the same files. A test's expected value comes from
> what was asked for, never from reading the code.
>
> Write no test that restates the code: a constant, a default, the names in a list, the words of a
> text or label, a record's shape, the markup's nesting or classes, that something removed is gone.
> Where something outside the code depends on the exact value (a parser, a file another build reads,
> a tool an agent calls, a script's selector), test it through what depends on it, or say in the test
> what does.
>
> One test for each behaviour and one row for each branch. A fact is asserted in one place. A test of
> a fake or a made-up scene is no test, unless the same test runs against the real thing. Assume git
> works. A test starts git, salon or a server only where that is what it tests, and one above the git
> adapter that starts git says why; the rest use the simulated repository. A test fails only where
> the code is wrong, on a busy machine too.
>
> A change that removes behaviour removes its tests. Fewer tests is no fault in a review.

In `Texts/plan.md`, in place of "which tests cover it": "and what a user would meet broken that a
test is to catch. Name no test for wording, constants or shape."

In `Texts/review-plan.md`, one more bullet: "A step that asks for a test of wording, constants or
shape that nothing outside the code reads is a finding."

After the `implement`, `implement-contained` roles: "Test only what a user could meet broken; write
no test that only repeats the code."

After the `review` role: "A new test that would pass whatever the change did, or that only repeats
the code, is a finding, as the project's own rule on tests, where it has one, says."

## Decided

- 2026-12-05, the request: "We should test things that have a decent probability of breaking for a
  user, not just restate the facts of the project via a test framework."
- The person, 2026-12-05, of tests in the process tier only because their fixture starts git: "I'd
  push back here on our need to 'test git'. We can assume that git works as intended, it is a
  hardened piece of software with significant reliability."
- **Choice 52 of SAL-TK-229: The words of the testing rule.** Option a (cowtrix, 2026-12-05): "The
  words as the plan gives them under "The words": AGENTS.md gets the full rule, and salon's texts
  tell planners and authors to name or write no test that restates the code, and reviewers to count
  one as a finding". Leads to: Every repository salon runs is held to the rule: its reviewers fail a
  new test that only repeats the code

## The author's choices

- **The rule comes first,** and every cut waits on it. This rests on the request.
- **The cut goes by family,** in two chains that can run side by side: tests outside the page, and
  tests of the page. Duplicates and theory rows come last, over what is left.
- **The simulation is not given a merge by lines.** It already does merges with nothing checked out,
  conflicts by file and working copies. A test that needs lines, bytes, links, hooks or git's diff
  stays on git and says so, unless changing its files keeps what it tests. A line merge would be a
  second git to keep true.
- **The contract suite stays on both implementations** and is merged by member, not thinned of
  promises: it is what lets the moved tests trust the simulation. It asks whether salon's adapter
  uses git correctly.
- **About a dozen driver tests stay end to end on git,** beside the adapter's tests and the
  `…GitTests` classes such as `HardeningGitTests`.
- **"Says why" is held by a scan:** a comment directly above the `process` mark of a class or test
  that uses `TestRepo`, outside the contract's git fixture.
- **Section D of `test_tiers_plan.md` is brought into line, by SAL-PL-21w,** since SAL-PL-21j,
  SAL-PL-21k, SAL-PL-21m and SAL-PL-21v do the work of D1 to D3 and D5. Reasons are kept in comments
  beside the tests and not in a list, which would go stale. D5's refusal of `TestRepo` gives way to the comment
  rule, since tests that need what the simulation lacks stay on git. D4 is left open: it is a
  measurement, best taken after the move. No box there is ticked by this plan's tasks, since that
  plan ticks a step only once a reader who did not build it has checked it.
- **`SkinSeamTests` is strengthened and `AGENTS.md` keeps its words:** only `Pages/PlanePage.razor`
  may name `Salon.UI.Plane`. The word list stays.
- **A timing test is kept only where time is the behaviour** (a hang, a stop, a wait that must not
  happen), with a bound many times what a busy machine takes. A bound that measures speed goes.
- **`SalonJson.Serialize(SalonConfig)` stays,** since the test repositories write configuration with
  it. Only tests of its written form go.
- **The slow tier is to make three successful publishes and one failing build.**
- **Gaps the research found elsewhere are left out,** beyond those a deletion here depends on. One
  is that `Elsewhere` in `src/Salon.Cli/Program.cs` does not take `merge`, though the dispatcher
  accepts `merge` with a task's address: a `merge` of a task another build started is not handed to
  that build. The plan leaves that as it is.
- **`tests/Salon.Eval.Tests` and `src/Salon.Eval` are left to SAL-PL-20.**
- **What this waits on.** The rule waits on SAL-PL-20a, which also changes `AGENTS.md`. Shared test
  files make later steps wait on SAL-PL-20c, SAL-PL-20d and SAL-PL-20g, and on SAL-PL-19d and
  SAL-PL-19n; the page's chain waits on SAL-PL-19s. SAL-PL-20's later steps and the rest of this
  plan can run side by side. SAL-PL-20f's reviewer calibration builds prompts from the `review` role,
  so a baseline pinned in SAL-PL-20k includes the new sentence only where SAL-PL-21a has landed.

## Open

Nothing.

## Steps

### The rule and what stands in

- [x] [[a]] {after SAL-PL-20a; by SAL-TK-254; small} **Say what to test.** `AGENTS.md` gains the section "What to test", and `src/Salon.Core/Texts/plan.md`, `src/Salon.Core/Texts/review-plan.md` and the roles in `src/Salon.Core/StepLibrary.cs` change, each exactly as the part "The words" of SAL-PL-21 and the person's answer under "Decided" give them. The sentence "One held by no test is held by these words alone" in `AGENTS.md` stays. Existing tests under `tests/` that copy a changed text are removed or cut down to computed behaviour, and no new test of the words is added. The test `The_planner_is_told_the_form_of_a_questions_entry_and_the_reviewer_that_salon_may_have_written_one` in `tests/Salon.Core.Tests/PlanWorkflowTests.cs` keeps its assertion of the paragraph in `Texts/plan.md` on a question's entry, which is the hold on a form salon parses until SAL-PL-21b writes a stand-in.
- [x] [[b]] {after a, SAL-PL-20g; by SAL-TK-255; small} **Hold formats before the cut.** Tests in `tests/Salon.Core.Tests` take the "Written on option a." line and the headings of a plan's questions out of `Texts/plan.md` and give them to the parser in `PlanQuestions.cs`, as `The_planners_example_step_has_a_title_salon_reads` does for a step. A further test finds every event type of `src/Salon.Core/Events.cs` by reflection and shows that each has a discriminator and survives a round trip.
- [x] [[c]] {after a, d, SAL-PL-19s; by SAL-TK-259; large} **Run the page's other scripts.** New tests in `tests/Salon.Engine.Tests/Scripts/` run `chat.js` and `tooltip.js` in the browser and cover what the tests that quote those scripts as text claim, and that the `data-jump` markup the component writes is what `chat.js` acts on. The quoting tests in `tests/Salon.UI.Tests/ChatTests.cs`, and any like them for `tooltip.js`, are then removed as "How a deletion is checked" says. `SkinSeamTests` gains a test that no file of `src/Salon.UI` outside `Plane/`, other than `Pages/PlanePage.razor`, names `Salon.UI.Plane`.
- [x] [[d]] {after a, SAL-PL-19d, SAL-PL-19n, SAL-PL-20g; by SAL-TK-256} **Mend tests that fail when busy.** Every test under `tests/Salon.Engine.Tests`, `tests/Salon.Host.Tests` and `tests/Salon.Providers.ClaudeCode.Tests` that asserts elapsed time or waits with a deadline is judged: the part "What is there already" lists the known ones, and a search for `Elapsed`, `Stopwatch` and `WaitAsync` finds others. A test that only measures speed, such as `A_mint_and_its_commit_are_quick_and_this_is_measured` and any in `CatalogueMarkTests` that counts nothing, is removed. A test where time is the behaviour compares against an event or a made clock where one can be had, and otherwise against a bound many times a loaded machine's, still far below what the fault would take. A lower bound stays where only wrong code can break it. The step's last message names each test judged and what was done.
- [x] [[e]] {after a, d, SAL-PL-20c; by SAL-TK-260} **Publish fewer builds.** In `tests/Salon.Host.Tests`, `InstallTests` and `InstallSourceInstalledTests` share one `InstalledSalon` through an xunit collection, the two tests that delete the marker share one rebuild, and `PublishedBuildTests` asks its questions of the installed version, so that the `slow` tier makes three successful publishes and one failing build, with every behaviour asserted now still asserted. The theory of commands that an installed salon hands elsewhere, in `InstallTests.cs`, becomes a first-tier test over the list in `src/Salon.Cli/Program.cs` (`Elsewhere`), made reachable to tests, with two rows left in `slow`. Which commands the list takes does not change. The step runs the `slow` classes and reports the builds made and the time taken.
- [x] [[x]] {after a, b, d, e; gate} **The rule and the mended tests land.** The person runs all of `dotnet test` on the plan's branch, reads the rule in `AGENTS.md` and salon's changed texts, and once it has landed installs salon from the repository's branch, so that the rule and the mended timing tests are in use before the cuts are done.

### Cutting outside the page

- [x] [[f]] {after b, d, e, x, SAL-PL-20d, SAL-PL-20g; large} **Cut fixed wording outside the page.** In the test projects other than `Salon.UI.Tests` and `Salon.Eval.Tests`, a test whose subject is a text salon wrote and nothing reads (a template, a role, a standing text with fixed arguments, a usage line), including assertions that an older wording is absent, is removed, and a test with computed behaviour as well is rewritten to the headings' presence and the supplied values. The part "What stays, though it looks like a pin" decides what is kept, and each kept string says in the test what reads it. The step reports as "How a deletion is checked" says.
  - [x] [[f.1]] {by SAL-TK-283} **Cut Desk and prompt wording.** In `AssemblyTests`, `DeskTests`, `DeskWritesTests`, `DeskFrictionTests`, `PlanStepTextsTests`, `PlanWorkflowTests`, `PromptTests`, `StepStandingTests` and `TextsTests` of `Salon.Core.Tests`, a test whose subject is a text salon wrote and nothing reads is removed, and one with computed behaviour as well is rewritten to the headings' presence and the supplied values, as "What stays, though it looks like a pin" decides and "How a deletion is checked" reports.
  - [x] [[f.2]] {by SAL-TK-286} Cut the remaining fixed wording in `Salon.Core.Tests`, `StepRulesTests` included, and `Salon.Tools.Mcp.Tests`, and in `DeskNotesStandingTests`, `OwnerNewsTests` and `DriverTests` of `Salon.Engine.Tests`, as step f says.
  - [x] [[f.3]] {by SAL-TK-288} Cut the remaining fixed wording, as step f says, in the role texts, usage lines, owner standing text, plan workflow, tool list, conflict and territory refusal tests of `Salon.Engine.Tests`, and the first-turn and second-server tests of `Salon.Host.Tests`.
  - [x] [[f.4]] {by SAL-TK-292} Cut fixed wording, as step f says, in `PlanBudgetTests`, `PlanChangeTests`, `PlanSummaryTests`, `DeskRoomTests`, `EscalationTests` and `Salon.Providers.ClaudeCode.Tests`.
  - [x] [[f.5]] {by SAL-TK-299} Cut the remaining fixed wording, as step f says, in the other files of `Salon.Engine.Tests` and `Salon.Host.Tests` not done by f.1 to f.3.
- [x] [[g]] {after f} **Cut constants and shape.** In the same projects as SAL-PL-21f, tests go that assert a constant, default, name, list or template's steps that nothing outside reads; a written form with no reader under `src/`, checked by search; that something removed stays removed; that code behaves "as it did" after a finished rewrite; or that cannot fail, such as a result compared with itself. The empty file `tests/Salon.Host.Tests/TempSlowSeekTests.cs` is deleted, `No_other_project_references_the_contract_yet` is removed, and the two tests of `SummaryAndCliTests` that return at once without `SALON_LIVE` are marked `live`. Scans that `AGENTS.md` names stay. The step reports as "How a deletion is checked" says.
  - [x] [[g.1]] {by SAL-TK-300} Cut written-form, template-shape, removed-thing and as-before tests of constants and shape in the Core, Engine and Host tests, delete the empty test file and mark the SALON_LIVE tests live.
  - [x] [[g.2]] {by SAL-TK-300} Judge the remaining tests of constants and shape outside the page, in Providers.ClaudeCode, Tools.Mcp and what is left of Core, Engine and Host, and run the changed process classes.
- [x] [[h]] {after g; by SAL-TK-302} **Cut tests of fakes outside the page.** In `tests/Salon.Engine.Tests` and the other projects of SAL-PL-21f, tests whose subject is `FakeProvider`, `TableCommandRunner`, `SimulatedTestRepo` or the simulation's extras beyond the contract are removed, as are driver tests in `SimulatedTestRepoDriverTests` that repeat another. `SimulatedVersusGitTests`, the contract suite and any test that stops a fixture passing for nothing stay. A behaviour of a double that other tests rely on and that no using test would show broken keeps one test. The step reports as "How a deletion is checked" says.

### Git

- [x] [[j]] {after h; by SAL-TK-304; large} **Make the simulation ready.** For each `process` class under `tests/Salon.Engine.Tests` and `tests/Salon.Host.Tests` that uses `TestRepo`, the step's last message says whether each test can run on `SimulatedTestRepo`, and where not, which of lines, bytes, links, hooks, git's diff, a started `salon`, a real command or a real clock holds it back; it also says whether `DeskRoom`, `DeskFeed` and `Catalogue` can be built with no git, and how `TestTierTests` judges them. Missing helpers are added to `SimulatedTestRepo`, with an extension for `TaskArchive` that the scan does not take for a starter, as `SimulatedTestRepoDrivers` is for `Driver`. Where the simulation answers differently from git on something the contract promises, the contract suite gains the case and `src/Salon.SourceControl.Simulated` is mended; no merge by lines is added. About a dozen driver tests that run a task end to end on git (reaching the gate, a failing check, a merge, a conflict, a rejection, a resume) are named and gathered in one `process` class that says it is the set.
- [x] [[k]] {after j; large} **Move engine tests off git.** Every test of `tests/Salon.Engine.Tests` that SAL-PL-21j's classes of reason do not hold back, and that is not in the named end-to-end set, an adapter test or a test of salon being tricked through git, runs on `SimulatedTestRepo` in the first tier with the same assertions; the largest files, such as `DeskRoomTests`, `CatalogueTests`, `ToolQueueTests`, `CannotDoTests` and `SummaryAndCliTests`, are among those read. Each test or class that still uses `TestRepo` has a comment above its `process` mark saying why. The step reports as "How a deletion is checked" says, with the first tier's time before and after.
  - [x] [[k.1]] {by SAL-TK-305} **Move the Desk engine tests off git.** `NamingTests`, `AssembledStartTests`, `CannotDoTests`, `DeleteToolTests`, `LimitDrivingTests`, `ProviderLimitDrivingTests` and the Desk and dispatch classes run on `SimulatedTestRepo` in the first tier with the same assertions.
  - [x] [[k.2]] {by SAL-TK-309} Move off git, as k says, the engine tests that use `TestRepo` outside `CheckQueueTests`, `ToolQueueTests`, `ToolsTests` and `CatalogueTests`, each test or class that stays on `TestRepo` saying why above its `process` mark, and report as "How a deletion is checked" says.
  - [x] [[k.3]] {by SAL-TK-310} Move off git the same way `CheckQueueTests`, `ToolQueueTests`, `ToolsTests` and the movable tests of `CatalogueTests`, each test or class that stays on `TestRepo` saying why above its `process` mark, and report as "How a deletion is checked" says, with the first tier's time before and after.
- [x] [[m]] {after k, e} **Move host tests to the first tier.** Tests of `tests/Salon.Host.Tests` that need git only as a fixture, such as feed tests in `DeskTests` whose subject is a conversation log, move to the simulation and the first tier where the host can be given the simulation; where the host cannot, the step's last message says so and the tests stay. Tests of `tests/Salon.Host.Tests` that start nothing, such as some in `ServeTests`, lose a class's `process` mark. Each class or test of `tests/Salon.Host.Tests` that still uses `TestRepo` has a comment above its `process` mark saying why. The step reports as "How a deletion is checked" says.
  - [x] [[m.1]] {by SAL-TK-311} Move the Desk feed, Desk wake, Desk notes and folder task feed tests of `tests/Salon.Host.Tests` to the simulation and the first tier.
  - [x] [[m.2]] {by SAL-TK-312} Move the other host tests that need git only as a fixture to the simulation and the first tier, say where the host cannot be given the simulation, in which case the tests stay, and report as "How a deletion is checked" says.
  - [x] [[m.3]] {after m.2; by SAL-TK-313} Take the `process` mark off the host tests that start nothing, say why above the `process` mark of each class or test of `tests/Salon.Host.Tests` that still uses `TestRepo`, and report as "How a deletion is checked" says.
- [x] [[u]] {after m; by SAL-TK-314; small} **Share the host page's fixture.** The tests of the class `HostTests` in `tests/Salon.Host.Tests/HostTests.cs` that write nothing share one repository, one set of tasks and one server through an xunit fixture, and a test that writes keeps a repository and server of its own. Every behaviour asserted before is still asserted, and the comment above the `process` mark of each class that uses `TestRepo` stays true. The step runs the changed classes and reports the time they take before and after.
- [x] [[v]] {after u; by SAL-TK-315; small} **Hold the reason for starting git.** `TestTierTests` in `tests/Salon.Core.Tests` gains a test that fails where a class or test using `TestRepo`, outside `tests/Salon.Core.Tests/SourceControl`, has no comment above its `process` mark, with a made-up source showing that the new test can fail. A class or test under `tests/` that the new test finds without a comment is given one that says why git is started.
- [x] [[w]] {after v; by SAL-TK-316; small} **Bring the tiers plan into line.** `docs/salon/plans/test_tiers_plan.md` is changed to match the code: the part "Tiers" states the rule on the comment above a `process` mark; D1 and D2 gain a note of what SAL-PL-21k and SAL-PL-21m moved and what stayed; D3 is rewritten to say that the reason for each class that stays is that comment, held by `TestTierTests`; D5 is rewritten to say that the scan requires the comment and does not refuse `TestRepo`; D4 stays as written; and the status lines at the top and under section D say what is now so. No box of `test_tiers_plan.md` is ticked. A reviewer holds each changed sentence against the files under `tests/`.

### Cutting the page's tests

- [x] [[n]] {after c, d, x, SAL-PL-19s; large} **Cut the page's wording and constants.** In `tests/Salon.UI.Tests`, tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed, such as `The_two_task_lists_are_gone` and `Nothing_in_Plane_reads_a_zoom_band`, and of "renders as it did" are removed or rewritten, with "What stays, though it looks like a pin" deciding. A page state with a branch in the component keeps a test of what is offered. Timing assertions in `MarkdownTests`, and any the page-timing test of SAL-PL-19a makes, are treated as the author's choice on timing says. The step reports as "How a deletion is checked" says.
  - [x] [[n.1]] {by SAL-TK-284} Cut the page's named tests of removed things, the source scans and wording tests found by name, and the speed bounds in `MarkdownTests`, with the report
  - [x] [[n.2]] {after n.1; by SAL-TK-284} Judge the tests found by searching for removed things and "renders as it did", by name and by what they assert is absent, and cut or rewrite them with "What stays" deciding, with the report
  - [x] [[n.3]] {after n.1; by SAL-TK-287} In tests/Salon.UI.Tests, files AddressUiTests to FrictionPageTests by name, cut or rewrite the remaining tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed and of "renders as it did", with "What stays" deciding and a page state with a branch keeping a test of what is offered, with the report
  - [x] [[n.4]] {after n.1; by SAL-TK-290} Do the same for the files of tests/Salon.UI.Tests from GivenUpUiTests to OutlineTests by name, and PageTests, PlanColumnTests, ProposalViewTests, RepositoryTests and SidebarTests, without the Markdown and Mock files, with the report
  - [x] [[n.5]] {after n.1; by SAL-TK-294} Do the same for the Markdown and Mock files and the other files of tests/Salon.UI.Tests from PlanOutlineTests to WorldSessionTests by name, with the report
- [x] [[p]] {after n; by SAL-TK-296} **Cut tests of mock scenes.** In `tests/Salon.UI.Tests`, tests that assert what a scene of `src/Salon.Mock` holds or what a pretend command does, such as most of `MockTests`, `MockInterveneTests` and `QueueSceneTests`, are removed. Tests stay that show a scene's tasks are folded from events and mapped as real ones, that every kind of node is in some scene, and that a scene `look` is told to show exists. A page behaviour that was tested only through a mock keeps a test of the component. The step reports as "How a deletion is checked" says.
- [x] [[q]] {after p; by SAL-TK-298; large} **Cut tests of markup and numbers.** In `tests/Salon.UI.Tests`, tests of tag names, class lists, child order, coordinates recomputed by a component's own formula and quoted stylesheet declarations are removed, or rewritten to what a person sees or does. Layout properties (nothing overlaps, nothing moved, order), computed stylesheet rules and attributes a script, style or screen reader depends on stay and say what depends on them. `HostSourceTests` and `SkinSeamTests` stay. The step reports as "How a deletion is checked" says. Markup assertions in `tests/Salon.Host.Tests/HostTests.cs` are left to SAL-PL-21r, because SAL-PL-21m and SAL-PL-21u may change that file.

### What is left

- [x] [[r]] {after v, q; large} **Merge duplicate tests.** Across `tests/` but `Salon.Eval.Tests`, a test whose fault a broader test would catch is removed, tests of one behaviour over one setup are merged, a fact asserted in several files (such as `Desk.StandingOf`'s strings) is asserted once, and files named for a round of work (`PlaneSecondPassTests`, `PlaneThirdPassTests`, `BarAndArchiveFixTests`, `NamedTaskAndDeskFixTests`) give what is new in them to the file of the thing tested. `MarkdownTextTests` is merged into `MarkdownTests`. The contract suite is merged by member with every promise still asserted. Markup assertions left in `HostTests.cs` are judged as in SAL-PL-21q. The step reports as "How a deletion is checked" says.
  - [x] [[r.1]] {by SAL-TK-317} `MarkdownTextTests` is merged into `MarkdownTests`, and the markup assertions left in `HostTests.cs` are judged as in SAL-PL-21q.
  - [x] [[r.2]] {by SAL-TK-318} `PlaneSecondPassTests`, `PlaneThirdPassTests`, `BarAndArchiveFixTests` and `NamedTaskAndDeskFixTests` give what is new in them to the file of the thing tested.
  - [x] [[r.3]] {by SAL-TK-319} The contract suite is merged by member with every promise still asserted.
  - [x] [[r.4]] {by SAL-TK-317} `Desk.StandingOf`'s strings are asserted once.
  - [x] [[r.6]] {by SAL-TK-320} Every other fact asserted in several files is asserted once.
  - [x] [[r.5]] {by SAL-TK-321} In `Salon.Providers.ClaudeCode.Tests` and `Salon.Tools.Mcp.Tests`, a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged; the step reports as "How a deletion is checked" says.
  - [x] [[r.7]] {by SAL-TK-322} In `Salon.Host.Tests`, a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged; the step reports as "How a deletion is checked" says.
  - [x] [[r.8]] {by SAL-TK-323} In `Salon.Core.Tests`, a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged; the step reports as "How a deletion is checked" says.
  - [x] [[r.9]] {by SAL-TK-324} In `Salon.UI.Tests`, the files `PlaneLayoutTests`, `PlaneSceneTests`, `PlaneTests` (its plan tests), `PlaneStepOutTests`, `PlaneFollowTests` and `PlaneStableLayoutTests`: a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged.
  - [x] [[r.10]] {by SAL-TK-325} In `Salon.UI.Tests`, the files named `Plane*` not named in the first part, and `PlaneTests` outside `PlaneWithAPlanTests`: remove a test a broader one would catch and merge tests of one behaviour over one setup.
  - [x] [[r.12]] {by SAL-TK-327} Duplicates removed and merged in `Salon.UI.Tests` for Archive, Bar, Chat, ChatState, ColumnCrumbs, CommandBar, CommandReportUi, Command, ConversationModel, DeclinedUi, Direction, FrictionPage, GivenUpUi, Layer, LongText and ProposalView tests
  - [x] [[r.13]] {by SAL-TK-330} The same in the `Salon.UI.Tests` files not yet swept: AddressUi, ChangeSign, DeskNotesPanel, Folder, GrantedStepDetail, Icon, InterveningUi, LimitUi, MachineBlock, MainLayout, Markdown, MergeNode, MergeUi, Mock, OneChat, OneTaskStep, Outline, Page, PlanColumn, PlanOutline, PlanOwner, QueuedStepDetail, Repository, Scope, SendBackAndFind, SentMoveUi, Sidebar, SkinContract, StopTask, StructuredTip, TaskGraphGeometry, TaskQuestionsUi, Tooltip, TurnFigures, UnchangedPassPage, UsageMeter, UsagePage, WaitsInside, WeightedBudgetUi, WorldColumn, WorldFrame, WorldSession
  - [x] [[r.11]] {by SAL-TK-326} In the `Catalogue*`, `Repository*`, `StepMark*`, `ArchivedTasks`, `TaskArchive*`, `SpendingLimit*` and `DeskNote*` test files of `Salon.Engine.Tests`, a test whose fault a broader test would catch is removed and tests of one behaviour over one setup are merged.
  - [x] [[r.14]] {after r.13; by SAL-TK-335} The same in these files of `Salon.Engine.Tests`: ApprovedPlanRulesTests, AssembledStartTests, CannotDoTests, CheckRerunTests, CheckStepRerunTests, CheckTurnTests, ClaimWarningsTests, CommandReportWordingTests, CommandRunnerSeamTests, CommandRunsTests, CommitCommandTests, CommitLinesTests, DeclineAndTagTests, DeleteToolTests, DescribeChangeRunTests, DeskEscalationTests, DeskFrictionReadingTests, DeskGateTests, DeskMergedInLastCommitTests, DeskRepositoryStateToolTests, DocsWorkflowTests, FrictionListTests, FrictionSummaryTests, HumanMovesSummaryTests, KeptReplyTests, LimitResetTests, MergeBackTests and NoAnswerTests.
  - [x] [[r.15]] {after r.13; by SAL-TK-337} The same in FetchToolTests, WebFetcherTests, LookToolTests, PageLookerTests, HeadlessBrowserTests, StopTaskTests, StoppedAtItsTimeTests, RetryAfterTests, RetryWaitTests, StandingChangeTests, UpToDateTests, RunningTasksTests, StepFilesTests, StepLibraryTemplateTests, ReportToolTests, ReportFrictionRunTests, RecordedReplyTests, RightsGrantDriverTests, RightsGrantSummaryTests and RightsTests.
  - [x] [[r.16]] {after r.13; by SAL-TK-339} The same in these files of Salon.Engine.Tests: ConversationArchitectureTests, ConversationHostChecksTests, ConversationHostRunTests, ConversationRefusalTests, DeskRoomTests, DeskRoomWritesTests, DeskTurnRulesTests, OwnerMendTests, OwnerNewsTests, OwnerRoomTests, PlanApprovalTests, PlanBudgetTests, PlanBuildingTests, PlanCarryTests, PlanGateMovesTests, PlanLandingTests, PlanMovesTests, PlanRewritingTests, PlanSchedulerTests, PlanSummaryTests and PlanTaskTests.
  - [x] [[r.17]] {after r.13; by SAL-TK-341} The same in the files of Salon.Engine.Tests not yet swept: AddressEngineTests, CheckQueueGitTests, CheckQueueTests, DriverSourceControlSeamTests, DriverTests, EndToEndOnGitTests, EscalationTests, GitSourceControlTests, HardeningTests, InterveningTests, LimitDrivingTests, MergeSafetyTests, NamingTests, PartsTests, PlanAddressStartTests, PlanAddressingTests, PlanBehindLogTests, PlanChangeTests, PlanChecksBegunTests, PlanChecksHeldTests, PlanChecksStoppedTests, PlanConflictTests, PlanDeclineTests, PlanFinishingTests, PlanMarkDoneTests, PlanNoteTests, PlanPricingTests, PlanRecheckTests, PlanShowTests, PlanTerritoryCheckTests, PlanTerritoryTests, PlanTerritoryWriteTests, PlanTickConflictTests, PlanWorkflowTests, PromptAndScratchTests, ProviderLimitDrivingTests, QuestionWaitTests, ReadingTests, RecordsTests, ResourceQueueTests, ResumeTests, ReviewFixTests, SimulatedScenarioTests, SimulatedVersusGitTests, StalledTaskTests, StoppedCheckTests, SummaryAndCliTests, TaskBudgetTests, ToolProcessTests, ToolQueueGitTests, ToolQueueTests, ToolsGitTests, ToolsTests, UnchangedPassStoreTests and every test file in Scripts.
- [x] [[s]] {after r} **Thin theory rows.** In every theory under `tests/` but `Salon.Eval.Tests`, rows are kept that reach a branch or boundary of their own or are a different way in, and the rest go; generated rows are cut to the distinct cases. The tables that "What stays, though it looks like a pin" names are kept whole. The step's last message names each theory thinned, the rows before and after and the branch each kept row reaches, and reports counts as "How a deletion is checked" says.
  - [x] [[s.1]] {by SAL-TK-342} Thin theory rows in Salon.Core.Tests: AddressTests, PlanTests, PlanPartsTests, LookToolTests, the claims, ignores, weights and limits settings theories, and one theory or a few each in DeleteFiles, Texts, CheckTimeout, Prompt, Validator, TaskSteps, StepLibrary, JsonAndGlob, ScopeConfig, CommitMessage and DescribeChange tests.
  - [x] [[s.2]] {by SAL-TK-343} Thin theory rows, keeping the What-stays tables whole, in all of Salon.Engine.Tests, Salon.Host.Tests, Salon.Providers.ClaudeCode.Tests, Salon.Tools.Mcp.Tests and Salon.UI.Tests, and in the Salon.Core.Tests theories the first part does not name or did not judge (including the other theories of ValidatorTests and ScopeConfigTests); report rows, branches and counts.
- [ ] [[t]] {after s, w; gate} **The cut lands.** The person runs all of `dotnet test` on the plan's branch, and sets the counts by tier, the times and the builds the `slow` tier makes against those before SAL-PL-21a, which the earlier steps' last messages give, and reads the rule in `AGENTS.md`.
