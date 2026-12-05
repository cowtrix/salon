---
task: 20261205-1450-plan
address: SAL-TK-229
workflow: plan
stopped: gate
started: 2026-12-05T03:50:06Z
ended: 2026-12-05T05:46:06Z
branch: sal/tk-229
base: c61979883de6a5485391f988c98ad1400621a171
tokens: 1092885
by-model: claude-opus-5-5=333381, claude-sonnet-5-5=426123
budget: 0
---

# Task 20261205-1450-plan

## Task

> Write a plan for cutting salon's tests down to those that earn their place, and for a rule on what to test from now on.
>
> The person, 2026-12-05: "We've grown our test load considerably but I want us to review how we choose what to test. Things like 'pinning tests' are worse than worthless. We should test things that have a decent probability of breaking for a user, not just restate the facts of the project via a test framework. Let's do some research into good questions to ask for a test to determine if it is actually needed, then apply that research to the project."
>
> The person, 2026-12-05, of the research's finding that about 300 tests are in the process tier only because their fixture starts git: "I'd push back here on our need to 'test git'. We can assume that git works as intended, it is a hardened piece of software with significant reliability."
>
> The research note is given whole below. It is at `research_notes/Testing/what_to_test.md` in the repository's folder but is not yet committed, so it is not in your worktree: work from the copy below. Its counts were made by script. Every count of tests to cut or move is an estimate from samples, and many files were sorted by test name alone. Check each family against the code before a step relies on it, and do not carry an estimate into a step's line as a fact.
>
> What the plan is to cover:
>
> - The rule. Wording for `AGENTS.md` on what to test and what not to, from the note's questions, and the matching changes to what salon tells its authors and reviewers in `src/Salon.Core/Texts/*.md` and wherever else the note found lines that push an agent to add a test per fact. A reviewer should hold a new test to the rule. This comes first, so that the cut is not undone by the next task.
> - The cut. Steps by family, as the note sorts them: duplicates, markup and exact numbers and stylesheet text, tests of fakes and mock scenes, fixed wording, constants and shape, theory rows that reach no branch of their own. Each step says what separates a test that goes from one that stays, in words a task can apply to tests the note did not read. Much of salon's product is text it computes: a test of computed text stays, a test of fixed wording goes unless something outside the code reads the exact words. The note's list of what looks like a pin and is not is to be kept to.
> - Git. Salon's own rules are tested on the simulated source control, in the first tier. A small set stays on real git at the adapter and where salon could be tricked through git, such as `HardeningGitTests`: these ask whether salon uses git correctly, not whether git works. A test above the adapter that starts git says why. Find out first whether `Salon.SourceControl.Simulated` can do what the moved tests ask of it (conflicts, merges with nothing checked out, worktrees), since that sets the size of the saving; where it cannot, say whether the plan extends it or leaves those tests.
> - The slow tier. The note says it publishes about seven builds where two or three would do. Check that, and plan the sharing if it holds.
> - Timing tests. `A_mint_and_its_commit_are_quick` (20 mints on real git, mean under 2 seconds) failed SAL-PL-18's landing on 2026-12-05 on a busy machine and passed when run again. A test that fails without the code being wrong is to be mended or removed; find the others like it.
> - The invariants in `AGENTS.md` that name the test that holds them. Those tests stay. The note says `SkinSeamTests` holds less than `AGENTS.md` claims: check it, and plan either the test or the words.
> - How anyone knows the cut lost nothing. Say what stands in for the removed tests where a fault they caught is still possible, and how a step's reviewer checks a deletion. The test counts before and after each step, by tier, are to be reported by the step.
>
> Order the steps so that those changing the same test files or fixtures come after one another. SAL-PL-19 and SAL-PL-20 are approved and running; SAL-PL-20 adds `src/Salon.Eval` and tests of its own. Say what this plan waits on of theirs, and keep to files they do not change where it can run beside them.
>
> The note:
> # What to test: questions for a test, and salon's tests held to them
>
> Research date: 2026-12-05. Two things were read. The first is what practitioners have published
> on which tests are worth having, fetched from the web that day; each quote gives its URL and how
> it was seen. The second is salon's own tests at commit `7a55d09`, read and not run: no build and
> no test run was made. Under "What the sources say" everything is the sources'. Everything from
> "The questions" on is a mapping made by the reader.
>
> The human, 2026-12-05: "We've grown our test load considerably but I want us to review how we
> choose what to test. Things like 'pinning tests' are worse than worthless. We should test things
> that have a decent probability of breaking for a user, not just restate the facts of the project
> via a test framework. Let's do some research into good questions to ask for a test to determine
> if it is actually needed, then apply that research to the project."
>
> How the tests were read: seven read-only agents took a share each and classified every test file
> from its test names, with bodies read as "Not read or not checked" says. Their findings were
> spot-checked against the files for fourteen of the tests named below; all fourteen were as
> reported. Counts of tests are from a script over `tests/`; counts of what to cut are estimates.
>
> ## The short of it
>
> - Salon has about 4,850 test methods, 6,500 cases with theory rows.
> - Tests that only restate the code are there, but they are about one test in thirteen, not the
>   bulk. About 360 methods are for deletion and about 180 more fold into a neighbour: 11% of
>   methods. About 470 theory rows can go besides. That is about 1,000 of 6,500 cases, 15%.
> - The larger cost is tier. About 300 tests sit in the process tier only because their fixture
>   starts git. They test driver, desk and catalogue logic that the simulated repository would
>   hold in the first tier. The slow tier publishes a build about seven times where two or three
>   would do.
> - Most of the suite is behaviour through a public seam and stays. A cut made by pattern, such as
>   "every test with `Assert.Contains` on a sentence", would lose several hundred real tests.
> - Nothing salon tells its agents says when not to write a test. The planner's text asks each
>   step to say "which tests cover it".
>
> ## What the sources say
>
> Quotes were returned by a fetch tool that reads the page and answers; none was seen as raw HTML.
> "Primary" means the tool quoted it from the author's own page. Several are parts of sentences.
>
> ### A test is for confidence, and only what could break is tested
>
> Kent Beck, answer to "How deep are your unit tests?", Stack Overflow, 2010. Seen in a secondary
> page quoting it (https://www.slideshare.net/slideshow/narrow-down-what-to-test/14579129); the
> primary page could not be fetched.
>
> - "I get paid for code that works, not for tests, so my philosophy is to test as little as
>   possible to reach a given level of confidence"
> - "If I don't typically make a kind of mistake (like setting the wrong variables in a
>   constructor), I don't test for it."
> - "When coding on a team, I modify my strategy to carefully test code that we, collectively,
>   tend to get wrong."
>
> JUnit 4 FAQ, https://junit.org/junit4/faq.html. Primary.
>
> - "No, just test everything that could reasonably break."
> - "if it can't break on its own, it's too simple to break."
> - "Test until fear turns to boredom."
>
> Vladimir Khorikov, "Unit tests value proposition", 2016-06-01,
> https://enterprisecraftsmanship.com/posts/unit-test-value-proposition/. Primary.
>
> - A valuable test "Has a high chance of catching a regression bug.", "Has a low chance of
>   producing a false positive." and "Provides fast feedback."
> - "trivial code is not worth to be tested because it's short and doesn't contain any business
>   logic."
> - "Once you get accustomed to tests failing with every bit of refactoring, you stop paying
>   attention to such failures"
>
> Martin Fowler, "TestCoverage", 2012-04-17, https://martinfowler.com/bliki/TestCoverage.html.
> Primary.
>
> - "You are testing too much if you can remove tests while still having enough."
> - "One sign you are testing too much is if your tests are slowing you down."
> - "The trouble is that high coverage numbers are too easy to reach with low quality testing."
>
> ### A test follows behaviour, not structure
>
> Kent Beck, "Test Desiderata", https://testdesiderata.com/. Primary. Twelve properties; the two
> that bear most:
>
> - Behavioral: "tests should be sensitive to changes in the behavior of the code under test."
> - Structure-insensitive: "tests should not change their result if the structure of the code
>   changes."
> - "Some properties interfere with each other. Making tests more predictive of production
>   behavior makes them slower."
>
> "Software Engineering at Google", chapter 12, "Unit Testing", 2020,
> https://abseil.io/resources/swe-book/html/ch12.html. Primary.
>
> - "a brittle test is one that fails in the face of an unrelated change to production code"
> - Of the ideal test: "after it's written, it never needs to change unless the requirements of
>   the system under test change."
> - "rather than writing a test for each method, write a test for each behavior."
> - "interaction tests check how a system arrived at its result, whereas usually you should care
>   only what the result is."
>
> Petrović, Ivanković, Fraser and Just, "Practical Mutation Testing at Scale: A view from Google",
> 2021, https://ar5iv.labs.arxiv.org/html/2102.11378. Primary. Mutation testing asks whether a
> test can fail when the code is made wrong. Google found most raw mutants not worth a test:
>
> - "developers at Google initially classified 85% of reported mutants as unproductive."
> - Tests written for those have a "change-detector nature (specifically testing the current
>   implementation rather than the specification)", which "violates testing best practices and
>   causes brittle tests and false alarms."
>
> ### Tests with no business value go
>
> James Coplien, "Why Most Unit Testing is Waste", 2014. Seen in a mirror of the text
> (https://gist.github.com/larsoleruben/bccc2f0ecf5847c431ea1ff6f0e5b49c); the original host did
> not answer.
>
> - "If you cannot tell how a unit test failure contributes to product risk, you should evaluate
>   whether to throw the test away."
> - "Throw away tests that haven't failed in a year."
> - "Turn most unit tests into assertions."
>
> ### Pinning has one fair use
>
> Michael Feathers, "Characterization Testing", 2016-08-08,
> https://michaelfeathers.silvrback.com/characterization-testing. Primary.
>
> - "The purpose of characterization testing is to document your system's actual behavior"
> - Such tests are "descriptions of what we have rather than statements of correctness."
> - "This is particularly useful when we want to refactor or rewrite."
>
> So a test that pins what the code does now is fair as scaffolding round a rewrite of code nobody
> dares change. No statement of his was found that such a test is taken down afterwards.
>
> ### Doubles and snapshots
>
> Khorikov, "When to Mock", 2020-04-15, https://enterprisecraftsmanship.com/posts/when-to-mock/.
> Primary.
>
> - "Asserting interactions with stubs is a common anti-pattern that leads to brittle tests."
> - "Only unmanaged dependencies should be replaced with mocks."
>
> Kent Beck, "Snapshot Testing: A Test Desiderata Perspective", 2023-07-07,
> https://newsletter.kentbeck.com/p/snapshot-testing. Primary, in parts. A snapshot "checked for a
> whole huge object structure, much of which was irrelevant to the behavior being tested."
>
> Kent C. Dodds, "Effective Snapshot Testing", 2017-10-30,
> https://kentcdodds.com/blog/effective-snapshot-testing. Primary. "Nobody reviews it, the only
> care anyone puts into it is to nuke it and retake it whenever there's a change".
>
> ### Tests written by agents
>
> Tian Pan, "The Test the Agent Wrote That Tests Nothing", 2026-05-17,
> https://tianpan.co/blog/2026-05-17-test-agent-wrote-that-tests-nothing. Primary; one
> practitioner's post. "An agent generating tests does not start from a failure. It starts from
> the code."
>
> Alshahwan and others (Meta), "Automated Unit Test Improvement using Large Language Models at
> Meta", 2024-02-14, https://arxiv.org/abs/2402.09171. Primary. Their filter: "TestGen-LLM discards
> any test case that does not pass on first execution." and "Any test that does not improve
> coverage is also discarded." A test that must pass at once on the code as it is can only agree
> with that code.
>
> Foster and others (Meta), "Mutation-Guided LLM-based Test Generation at Meta", 2025-01-22,
> https://arxiv.org/html/2501.12862. Primary. Their later filter keeps a generated test only if it
> fails on a deliberately broken copy of the code: "these tests have value, since they catch
> faults that would otherwise go undetected."
>
> Hora and Robbes, "Are Coding Agents Generating Over-Mocked Tests? An Empirical Study",
> 2026-01-30, https://arxiv.org/abs/2602.00409. Primary, abstract only. "coding agents are more
> likely to modify tests and to add mocks to tests than non-coding agents."
>
> ### Where the sources disagree
>
> - **Against the stance.** The same Google book, chapter 11
>   (https://abseil.io/resources/swe-book/html/ch11.html, primary): "test everything that you
>   don't want to break", and the Beyoncé Rule, "If you liked it, then you shoulda put a test on
>   it." Beck, the JUnit FAQ and Coplien test only what could reasonably break. The book also
>   says "A bad test suite can be worse than no test suite at all."
> - **Coplien against his critics.** Henrik Warne, 2014-09-04
>   (https://henrikwarne.com/2014/09/04/a-response-to-why-most-unit-testing-is-waste/, primary):
>   "if a unit test fails, it fails as you are developing the code." A test that has never failed
>   on the main branch may have failed a hundred times on the author's machine. "Has not failed
>   in a year" is therefore a poor measure, and no question below uses it.
> - **On level.** Coplien and DHH ("TDD is dead. Long live testing.", 2014-04-23,
>   https://dhh.dk/2014/tdd-is-dead-long-live-testing.html) prefer tests of the whole system.
>   Fowler's pyramid and Google prefer many small tests, since tests through the UI are "brittle,
>   expensive to write, and time consuming to run"
>   (https://martinfowler.com/bliki/TestPyramid.html).
> - **Feathers against the change-detector.** Feathers treats asserting the current output as
>   fair where its purpose is declared. Google's paper calls testing "the current implementation
>   rather than the specification" a fault. They agree only where the pin is of behaviour a user
>   sees and is named as scaffolding.
> - **Mutation score against structure-insensitivity.** A test should be able to fail, yet a
>   suite written to kill every mutant is a suite of change detectors.
>
> ## The questions
>
> Put to one test, in this order. Each is answered yes or no from the test and the code under it.
> The first three delete. The fourth overrides them.
>
> | | Question | Answer that decides | From |
> |---|---|---|---|
> | 1 | Can the test fail while the code compiles, other than by someone editing the very value it asserts? | No: delete. | JUnit FAQ, "too simple to break"; Khorikov on trivial code |
> | 2 | If it failed, would a user have met a fault? A user is the person at the page or the command line, an agent given salon's texts and tools, or another salon build reading the same files. | No, someone only changed the code or the words on purpose: delete. | Coplien, "contributes to product risk"; Beck, Behavioral |
> | 3 | Is the expected value a copy of what the code holds: the same sentence, constant or list, so that every intended edit is made twice? | Yes: delete. | Google, "change-detector nature"; the Google book, "never needs to change unless the requirements ... change" |
> | 4 | Does anything outside the code under test depend on the exact value: a parser of the words, a file or log another build reads, a tool's schema an agent calls, a script that selects on an attribute, an invariant AGENTS.md names with its test? | Yes: keep, whatever questions 1 to 3 said. Say in the test what depends on it. | Beck, Predictive; Feathers |
> | 5 | Was the expected value taken from running the code, not from what was asked for? | Yes, and no rewrite is under way that the test protects: delete. | Feathers; Pan; Meta's first filter |
> | 6 | Would a broader test fail for the same fault? | Yes: delete the narrower, or merge the two. | Fowler, "remove tests while still having enough"; the Google book, "a test for each behavior" |
> | 7 | Does it assert what a user sees or does, or structure: a private member, a class name, nesting, the order of calls, the text of a source file? | Structure: rewrite to the outcome, or delete where the outcome is already held. | Beck, Structure-insensitive; the Google book on interaction tests |
> | 8 | Is the thing it asserts a fake, a fixture or a made-up scene? | Yes: delete, unless one suite runs against the double and the real thing both. | Khorikov, "When to Mock"; Hora and Robbes |
> | 9 | Does each row of a theory reach a branch or boundary the others do not? Is the mistake one that is made here? | No: thin to one row a branch. | Beck, "a kind of mistake"; JUnit FAQ |
> | 10 | Is it in the cheapest tier that can show the fault? | No: move it down, or share its fixture. | Beck, "more predictive ... makes them slower"; Fowler's pyramid |
>
> Question 2 is the stance itself. Question 4 is where the code pulls against it: much of what
> looks like a pin in salon is a format or a contract. Question 5 is the fair use of pinning and
> its limit.
>
> ## Taking stock
>
> By script over `tests/`, 2026-12-05. A method is a `[Fact]` or a `[Theory]`. A case is a fact or
> an `[InlineData]` row; a theory fed by `MemberData` counts once, so cases are undercounted.
>
> | Project | Files with tests | Facts | Theories | InlineData rows | Cases: first | process | slow | live |
> |---|---|---|---|---|---|---|---|---|
> | `Salon.Core.Tests` | 89 | 1,131 | 154 | 827 | 1,956 | 15 | | |
> | `Salon.Engine.Tests` | 136 | 1,518 | 152 | 543 | 1,220 | 851 | | |
> | `Salon.Host.Tests` | 30 | 333 | 31 | 131 | 34 | 368 | 62 | |
> | `Salon.Providers.ClaudeCode.Tests` | 5 | 50 | 16 | 58 | 51 | 55 | | 2 |
> | `Salon.Tools.Mcp.Tests` | 1 | 20 | 2 | 7 | | 27 | | |
> | `Salon.UI.Tests` | 72 | 1,237 | 202 | 556 | 1,845 | | | |
> | All | 333 | 4,289 | 557 | 2,122 | 5,106 | 1,316 | 62 | 2 |
>
> 4,846 methods, 6,486 cases. The source control contract
> (`tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`, 129 methods) is abstract
> and runs twice, once against the simulation in the first tier and once against git in the
> process tier; the table counts it once, as first. `tests/StubClaude`, `tests/StubSalon` and
> `tests/QueueProbe` are programs the tests start, with no tests of their own.
>
> ## The families
>
> Counts are of methods, rounded, from the seven shares. "Sure" is how sure the reader is of the
> verdict, not of the count. Paths are under `tests/`.
>
> ### Kept
>
> **Logic through a public seam. About 2,300. Keep. Sure: high.** Events folded into state, the
> plan scheduler, the driver over the fake provider, parsing of plans and `salon.json`, budgets and
> claims arithmetic, layout geometry held as properties ("nothing overlaps", "nothing moved").
> What marks one: the expected value follows from inputs the test chose.
>
> - `Salon.Engine.Tests/PlanSchedulerTests.cs:433`
>   `A_repositorys_branch_that_conflicts_with_the_plans_is_recorded_once_and_what_starts_is_one_mend`.
> - `Salon.Core.Tests/ResourceBudgetTests.cs:90`
>   `Memory_is_admitted_against_what_is_free_less_the_reserve_less_what_held_claims_have_yet_to_take`.
> - `Salon.Engine.Tests/ResumeTests.cs:19` `A_task_stopped_dead_resumes_to_the_same_result`: eight
>   rows, each a different crash point.
>
> **Text that is computed. About 150. Keep. Sure: high.** Salon's product is largely what it tells
> an agent. A test of a cut at a limit, a quotation that a task's words cannot end, a fence that
> text from outside cannot break, or a section present only where a tool is offered, is a test of
> logic that happens to yield prose.
>
> - `Salon.Core.Tests/PromptTests.cs:439` `Text_from_outside_cannot_pass_for_a_section_of_the_prompt`.
> - `Salon.Core.Tests/ConversationTests.cs:381`
>   `A_recap_of_what_the_agent_said_holding_the_marker_or_tildes_cannot_pass_for_a_section`.
> - `Salon.Core.Tests/DeskTests.cs:383` `A_quotation_mark_in_a_reason_cannot_end_the_quotation_of_it`.
>
> **The page acted on. About 550. Keep. Sure: high.** A click, key or submit, then what was sent,
> what is selected, or what text appeared. A class name used only to find the element is fine.
>
> - `Salon.UI.Tests/OneChatTests.cs:410`
>   `A_second_submit_while_a_send_is_under_way_is_refused_and_the_box_stays_enabled`.
> - `Salon.UI.Tests/SkinContractTests.cs:118`
>   `Arrows_move_between_siblings_enter_goes_in_and_escape_comes_out`: one contract, run against
>   both skins.
> - `Salon.UI.Tests/PlanColumnTests.cs:651`
>   `A_move_under_way_is_not_sent_twice_and_its_answer_stays_with_its_plan`.
>
> **The page shown, with a branch under it. About 190. Keep most. Sure: medium.** A state is
> rendered and the text or the buttons offered are asserted. Keep where the component has a branch
> for it. Delete where the only content is a fixed label or tip.
>
> **Formats read across builds. About 140. Keep. Sure: high.** Event discriminators, old log
> lines, `catalogue.json`, `task.lock` and `task.owner`, the provider's stream, tool names and
> parameters. A task stays on the build that started it, so two builds read one log. The strongest
> hold a literal line from an old build.
>
> - `Salon.Core.Tests/TaskStepsTests.cs:64`
>   `A_task_with_no_plan_writes_no_steps_and_an_old_log_reads_as_none`.
> - `Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs:41`
>   `A_recorded_edit_session_becomes_a_tool_call_a_changed_file_text_usage_and_success`.
> - `Salon.Engine.Tests/ReadingTests.cs:74` `A_line_that_cannot_be_read_ends_the_read_there_and_says_so`.
>
> **Scans of the source. About 35. Keep about 28. Sure: high for those AGENTS.md names.** See "The
> invariants' tests". The rest are scans for a design seam nobody named, or for a literal line.
>
> - Delete `Salon.UI.Tests/PlaneSecondPassTests.cs:192` `Nothing_in_Plane_reads_a_zoom_band`: it
>   asserts the line `var zoomedOut = zoom < _zoom - 0.0001;` and that the word `zoom` occurs three
>   times in `Plane.razor`. The next test in the file holds the behaviour.
> - Delete `Salon.Core.Tests/SourceControlContractTests.cs:101`
>   `No_other_project_references_the_contract_yet`: a list of exemptions that grows with each user.
>
> **Rules computed over the stylesheet. About 15. Keep. Sure: medium.** They read CSS, which looks
> like structure, but they compute what a person perceives and catch the next rule added.
>
> - `Salon.UI.Tests/LayerTests.cs:197` `Muted_text_can_be_read_on_every_layer_and_on_its_hover`:
>   contrast of 4.5 or more from the declared colours.
> - `Salon.UI.Tests/PlanePageTests.cs:466`: every selector that animates is stilled under reduced
>   motion.
>
> **Scripts run in a browser. 116, process tier. Keep. Sure: high.** `Salon.Engine.Tests/Scripts/`
> is the only test of `bar.js`, `plane.js` and the browser driver. It came from
> SAL-PL-16, which replaced tests that read the scripts as text.
>
> - `Salon.Engine.Tests/Scripts/BarScriptTests.cs:319`
>   `Enter_pressed_while_composing_submits_nothing_and_is_left_to_the_browser`.
>
> **What the component asks of its script. About 30. Keep. Sure: high.** They look like assertions
> on a mock's calls, and are the only first-tier hold on the C# half of `plane.js` and
> `tooltip.js`.
>
> - `Salon.UI.Tests/PlaneScenePageTests.cs:1140`: a view reported for an earlier passage is ignored.
>
> **Processes that are the subject. About 500 cases. Keep. Sure: high.** The git adapter, locks, a
> killed driver, two processes racing, exit codes, the installer.
>
> - `Salon.Host.Tests/TaskLockTests.cs:249`
>   `A_killed_driver_takes_its_check_with_it_and_does_not_block_the_next`.
> - `Salon.Engine.Tests/GitSourceControlTests.cs:276`
>   `A_merge_that_conflicts_is_undone_with_the_checkout_as_it_was`.
>
> ### Cut
>
> **Wording of a fixed text. About 80 whole methods, and lines inside about 150 more. Delete the
> methods; cut the lines. Sure: high.** The subject is `Texts.Template(x)`,
> `StepLibrary.Find(x).Role`, `Desk.Standing(...)` with fixed arguments, a usage line, a label or a
> tip, and the assertion is a sentence. Nothing reads the words. Many also assert that an older
> wording is absent, which records an edit and guards nothing.
>
> - `Salon.Core.Tests/DeskFrictionTests.cs:16`
>   `The_standing_text_holds_what_the_desk_is_told_of_friction_word_for_word`.
> - `Salon.Core.Tests/PlanWorkflowTests.cs:150`
>   `The_planner_is_told_to_ask_what_is_the_persons_and_the_reviewer_to_fail_a_choice_not_put_to_them`:
>   paragraphs of `plan.md` copied, and three old wordings asserted gone.
> - `Salon.Core.Tests/DeskTests.cs:201` `The_standing_gives_the_desk_its_goal_before_anything_it_may_do`:
>   five paragraphs copied. Eleven more in that file are the same.
> - `Salon.UI.Tests/ChatStateTests.cs:428`: a whole tip sentence, and four old wordings asserted gone.
>
> What separates this from "Text that is computed": whether a branch, a limit or an escape would
> have to be wrong for the test to fail. Where a test has both, keep the heading's presence or
> absence and the values the test supplied, and drop the sentences salon wrote.
> `Salon.Core.Tests/PromptTests.cs:420` is the pattern to rewrite towards. About 60 methods need
> that rewrite, which costs more than a deletion.
>
> **Constants, defaults and lists. About 45. Delete. Sure: high.** A tool's name, a prefix, the
> names in a registry, a template's steps, a record's default.
>
> - `Salon.Core.Tests/AddressTests.cs:157` `The_kind_of_a_task_is_TK`.
> - `Salon.Engine.Tests/PartsTests.cs:47` `Reviewed_adds_two_loops_with_a_limit_of_two`.
> - `Salon.Engine.Tests/RightsTests.cs:112`: the registry holds the nine rights.
> - `Salon.UI.Tests/MockTests.cs:69` `The_named_scenes_are_the_ones_the_plan_lists`: the list by hand.
>
> Keep a default a person relies on unwritten where it sits beside its range check
> (`Salon.Core.Tests/PlanTests.cs:525`), and a boundary exercised at both sides
> (`Salon.Core.Tests/CannotDoTests.cs:45`).
>
> **Shape and round trips with no reader. About 30. Delete. Sure: medium-high.**
> `SalonJson.Serialize(SalonConfig)` (`src/Salon.Core/SalonJson.cs:614`) has no caller under `src/`;
> only tests call it. Each "written back" test of the configuration guards a path no user meets.
>
> - `Salon.Core.Tests/CheckFormTests.cs:32`, `Salon.Core.Tests/CheckIgnoresTests.cs:39`,
>   `Salon.Core.Tests/ClaimsConfigTests.cs:123`.
>
> Keep `Serialize(Workflow)`: the driver writes it as `workflow.json`
> (`src/Salon.Engine/Driver.cs:323`).
>
> **Markup, exact numbers and stylesheet text. About 175. Delete or rewrite about 120. Sure:
> medium.** Tag names, class lists, child order, coordinates recomputed by the razor's own formula,
> a declaration such as `--panel: var(--layer-1)`.
>
> - `Salon.UI.Tests/BarAndArchiveFixTests.cs:345` `The_bar_is_the_second_thing_in_the_header_after_the_name`.
> - `Salon.UI.Tests/PlaneScenePageTests.cs:809`: a label's `y` equals `r + Math.Max(4, r * 0.11) + 14`,
>   the razor's formula copied; `Salon.UI.Tests/PlaneSecondPassTests.cs:416` copies it again.
> - `Salon.UI.Tests/LayerTests.cs:101`
>   `The_frame_and_the_page_ground_are_layers_and_the_dark_scheme_leaves_them_alone`.
> - `Salon.Host.Tests/HostTests.cs:69`: `<div class="world"></div>` and the absence of classes.
>
> Keep where a script or stylesheet selects on the attribute (see "Kept though it looks like a
> pin"), and where the attribute is what a screen reader says: `aria-activedescendant`,
> `aria-pressed`, `role="alert"`.
>
> **Tests of doubles. About 150. Delete about 115. Sure: medium.** `FakeProvider`'s reply matching,
> `TableCommandRunner`, `SimulatedTestRepo`, and `Salon.Mock`'s scenes and pretend commands.
>
> - `Salon.Engine.Tests/SimulatedTestRepoTests.cs:127` `Dispose_removes_the_folder`; the whole file, 10.
> - `Salon.Engine.Tests/ConversationHostTests.cs:187`: the fake's first matching reply is said.
> - `Salon.UI.Tests/MockInterveneTests.cs:43`: the mock's own retry command.
> - `Salon.UI.Tests/QueueSceneTests.cs:34`: what the `queue` scene holds.
>
> Keep what holds a double to the real thing or stops a fixture passing for nothing:
> `Salon.Engine.Tests/SimulatedVersusGitTests.cs:28` and `:57`;
> `Salon.UI.Tests/MockTests.cs:127`
> `A_scenes_tasks_are_folded_from_events_and_mapped_as_real_ones_are`, and `:171`, that every kind
> of node is in some scene; `Salon.Engine.Tests/Scripts/ScriptFixtureTests.cs:27`
> `An_error_of_the_page_fails_the_test`. `Salon.Mock` ships, and `look` serves it, which is the
> case for keeping those few.
>
> **Something removed stays removed. About 8 methods and many lines. Delete. Sure: high.**
>
> - `Salon.UI.Tests/OneChatTests.cs:1268`
>   `The_stylesheet_has_nothing_left_of_the_docked_chat_in_the_column`.
> - `Salon.UI.Tests/OutlineTests.cs:256` `The_two_task_lists_are_gone`.
>
> **Pins left from a rewrite. About 10. Delete. Sure: high.** Named "as it always has" or "renders
> as it did". This is Feathers' fair use, with the scaffolding left up.
>
> - `Salon.Engine.Tests/RightsTests.cs:47`: compares against a second copy of the old rule.
> - `Salon.Engine.Tests/StepLibraryTemplateTests.cs:20`: ten rows of role text.
> - `Salon.UI.Tests/PlanOutlineTests.cs:127` `A_world_with_no_plan_renders_as_it_did`.
>
> **Cannot fail. About 6. Delete. Sure: high.**
>
> - `Salon.Engine.Tests/CatalogueMarkTests.cs:264` `Each_mint_costs_one_git_call_and_this_is_measured`:
>   counts no call; asserts a mean under two seconds, so it fails only on a loaded machine.
> - `Salon.Engine.Tests/SummaryAndCliTests.cs:207` `The_same_log_always_gives_the_same_summary`.
> - `tests/Salon.Host.Tests/TempSlowSeekTests.cs` is an empty file, committed.
>
> **Duplicates. About 180 merged away. Merge. Sure: medium.** Three kinds.
>
> - One file repeats another: `Salon.UI.Tests/MarkdownTextTests.cs` renders the same component as
>   `MarkdownTests.cs` (13 of 21 repeat it); `Salon.Engine.Tests/SimulatedTestRepoDriverTests.cs`
>   repeats four driver tests.
> - One fact a test over the same setup: `Salon.Core.Tests/GivenUpViewTests.cs:108`, `:117`,
>   `:125`; the source control contract, "one test per promise", where about 25 fold by member and
>   each costs several git processes in its process run.
> - One fact in several places: `Desk.StandingOf` wording in four files;
>   `Salon.UI.Tests/PlanePageTests.cs:118`, `:128`, `:141` repeat `WorldFrameTests.cs:260`, `:270`,
>   `:22`. Files named for a round of work (`PlaneSecondPassTests`, `PlaneThirdPassTests`,
>   `BarAndArchiveFixTests`, `NamedTaskAndDeskFixTests`) hold about a third repeats; what is new in
>   them belongs in the file of the thing tested.
>
> **Theory rows. 2,122 rows; thin about 470. Sure: medium.** Keep one row for each branch and each
> boundary.
>
> - `Salon.UI.Tests/PlaneThirdPassTests.cs:80`: 90 generated rows, about 30 distinct.
> - `Salon.Core.Tests/AddressTests.cs:51`: 38 rows, about 15 branches.
> - `Salon.UI.Tests/BarTests.cs:154`: 19 rows, about 8 branches.
> - `Salon.Host.Tests/InstallTests.cs:433`: 12 rows in the slow tier, each a repository, a stub
>   install and two processes, over one list in `src/Salon.Cli/Program.cs:377`. Test the list in
>   the first tier and keep two rows.
>
> Keep whole the tables where each row is a different way in:
> `Salon.Engine.Tests/WebFetcherTests.cs:116` (37 address bypasses),
> `Salon.Core.Tests/ToolCommandTests.cs` (shell quoting), `Salon.UI.Tests/MarkdownTests.cs:538`
> (hostile markup).
>
> ### Moved
>
> **Logic held in the process tier by its fixture. About 300 methods. Move to the first tier.
> Sure: high of the cause, medium of the count.** `TestRepo` starts git. A test whose only use of
> it is `repo.Driver(new FakeProvider(...))`, `repo.Events` or a folder needs no git: `Driver`,
> `DeskRoom` and `Catalogue` each take a source control, and `SimulatedTestRepo` with
> `TableCommandRunner` is the first-tier fixture already in use. Keep in the process tier what
> calls `repo.Git(...)`, starts `salon`, stops or times a real command, or waits on a real clock.
>
> - `Salon.Engine.Tests/CannotDoTests.cs:39`
>   `An_author_step_that_ends_well_and_changes_nothing_has_failed_and_says_so`: fake provider,
>   events, outcome; the class is marked `process`.
> - `Salon.Engine.Tests/DeskRoomTests.cs`: 38 of 44. `Salon.Engine.Tests/CatalogueTests.cs`: 24 of 34.
> - `Salon.Engine.Tests/ToolQueueTests.cs`: 18 of 24, which already use a fake queue.
> - `Salon.Host.Tests/DeskTests.cs`: about 22 feed tests whose subject is a conversation log.
> - Twelve tests start nothing and carry a class's `process` mark: `Salon.Host.Tests/ServeTests.cs:90`,
>   `:127`, `:141`, `:304`, `:317`, `:359`, and others.
>
> **Fixtures paid too often. Sure: medium; no time was measured.**
>
> - `Salon.Host.Tests/HostTests.cs` builds a repository, two tasks and a server for each of 35
>   runs, and writes nothing. One shared fixture pays it once.
> - The slow tier publishes about seven builds: one shared, four forced again in
>   `Salon.Host.Tests/InstallTests.cs` (`:183`, `:207`, `:254`, `:272`), one more for three tests of
>   `InstallSourceTests.cs`, and one for `PublishedBuildTests.cs`, which the installer's own check
>   nearly repeats. Two or three would do.
> - `Salon.Engine.Tests/SummaryAndCliTests.cs:800` and `:837` return at once without `SALON_LIVE`
>   and so pass empty in the process tier. Mark them `live`.
>
> ## Kept though it looks like a pin
>
> Question 4. Each names what depends on the value.
>
> - **`Desk.StandingOf` strings** (`Salon.Core.Tests/DeskTests.cs:109`): written into the Desk's
>   log and compared on later runs (`src/Salon.Core/Desk.cs:534`, `src/Salon.Engine/DeskRoom.cs:169`).
>   A reworded standing has a new build tell the Desk of every finished task again. Keep once, not
>   in four files.
> - **Lines salon adds to a stopped check's output** (`Salon.Core.Tests/CheckOutputTests.cs:31`):
>   read back by pattern (`src/Salon.Core/CheckOutput.cs:21`).
> - **Conversation marks** such as `[Salon]` and `The user:`
>   (`Salon.Core.Tests/ConversationTests.cs:320`): `src/Salon.Engine/DeskRoom.cs:264` refuses a
>   note that begins with one, from a list copied by hand.
> - **"Written on option a." and the plan's headings** (`Salon.Core.Tests/PlanWorkflowTests.cs:168`):
>   `src/Salon.Core/PlanQuestions.cs:23` and `:256` parse them. The dependence is real but a copied
>   sentence does not hold it. Recast as `Salon.Core.Tests/TextsTests.cs:131`
>   `The_planners_example_step_has_a_title_salon_reads`, which takes the example out of `plan.md`
>   and gives it to the parser. Add that test before the wording tests of `plan.md` go.
> - **Event discriminators and old log lines**: every test under "Formats read across builds".
> - **`driving <id>`** (`Salon.Engine.Tests/AddressEngineTests.cs:486`) and
>   **`listening on http://127.0.0.1:<port>`**: one build parses another's output
>   (`src/Salon.Cli/TaskLauncher.cs:15`, `src/Salon.Cli/Installer.cs:269`).
> - **The `by-model:` line and `Approved/summary.md`** (`Salon.Engine.Tests/SummaryAndCliTests.cs:39`,
>   `:112`): committed summaries of older builds are read back (`src/Salon.Engine/PlanPricing.cs:125`).
>   It is the suite's one snapshot, small and of a parsed file.
> - **The exact command line given to Claude Code**
>   (`Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs:265`): one for each shape. Only the
>   `live` tier holds the stub to the real program, so these are the default tiers' one guard.
> - **Tool names and parameters over MCP** (`Salon.Tools.Mcp.Tests/ServerTests.cs:72`): the schema
>   an agent calls. Drop the descriptions asserted beside them.
> - **Attributes a script selects on**: `data-enter-sends` (`Salon.UI.Tests/ChatTests.cs:224`,
>   for `chat.js:14`); `data-bar-open`, `data-bar-close` and `textarea.bar-input`
>   (`Salon.UI.Tests/OneChatTests.cs:99`, for `bar.js`); that the component never rewrites `.plane`'s
>   class (`Salon.UI.Tests/PlaneBehaviourTests.cs:146`, for the classes `plane.js` adds);
>   the five fields of `data-passage` (`Salon.UI.Tests/PlaneScenePageTests.cs:997`).
> - **Commands the page tells the person to type** (`Salon.UI.Tests/InterveningUiTests.cs:284`):
>   pasted into the command line. One theory would do for the seven tests.
> - **Commit kinds, protected paths, exit codes 0 to 4**: typed by a person, named in AGENTS.md, or
>   read by scripts and the launcher.
> - **`"Waiting on you"`** (`Salon.UI.Tests/ChatTests.cs:1021`):
>   `src/Salon.UI/World/WorldColumn.razor:113` compares a label to it. The comparison is the fault;
>   the test stays until it is mended.
>
> ## The invariants' tests
>
> AGENTS.md names a test for each. All stay.
>
> | Invariant | Test | Holds it? |
> |---|---|---|
> | `Salon.Core` does no I/O | `Salon.Core.Tests/ArchitectureTests.cs:36`, with the scanner's own check at `:42` | Yes. |
> | Core and Engine reference no provider | `Salon.Engine.Tests/ConversationArchitectureTests.cs:23`, `:37`, `:58` | Yes. `PartsTests.cs:11` repeats it. |
> | `Salon.Host` writes no file and starts no process | `Salon.Host.Tests/HostTests.cs:343` | Yes, as a list of forbidden substrings. It misses a write spelt another way, such as `using static System.IO.File`. `:319` holds the same by behaviour. |
> | Nothing outside `Plane/` knows where anything is drawn | `Salon.UI.Tests/SkinContractTests.cs:510`, with its own check at `:495` | Less than the words say. It is a list of forbidden words (`ring`, `slot`, `zoom`, `band`, `Mark`, `Region`, `PlaneLayout`) over `src/Salon.UI` outside `Plane/`. It would pass code that used `x`, `y` or `translate(`, and it fails an innocent "ring". "No file outside `Plane/` but `PlanePage.razor` names `Salon.UI.Plane`" would hold more. |
> | A test with no tier starts no process | `Salon.Core.Tests/TestTierTests.cs:48` | Yes. |
>
> A scan's check of itself (that it found the files it means to read) looks like a test of a test
> and is what stops the scan passing on nothing. Keep each.
>
> ## The files with most to gain
>
> Methods removed is deletions and merges together.
>
> | File | Methods | Removed | Rows thinned | What |
> |---|---|---|---|---|
> | `Salon.Engine.Tests/SimulatedScenarioTests.cs` | 30 | 24 | | the simulation's extras beyond the contract |
> | `Salon.UI.Tests/MockTests.cs` | 35 | 22 | 3 | the made-up scenes |
> | `Salon.Core.Tests/SourceControl/SourceControlContractTests.cs` | 129, run twice | 25 | | merge by member; saves 25 in each tier |
> | `Salon.Core.Tests/DeskTests.cs` | 58 | 18 | 3 | standing text copied |
> | `Salon.UI.Tests/MockInterveneTests.cs` | 19 | 14 | 10 | the mock's commands |
> | `Salon.UI.Tests/MarkdownTextTests.cs` | 21 | 13 | 14 | repeats `MarkdownTests` |
> | `Salon.UI.Tests/MarkdownTests.cs` | 68 | 12 | 30 | Markdig's own behaviour; keep safety and limits |
> | `Salon.UI.Tests/ChatStateTests.cs` | 35 | 12 | | labels and tips |
> | `Salon.Engine.Tests/SimulatedTestRepoTests.cs` | 10 | 10 | | the fixture |
> | `Salon.Engine.Tests/ConversationHostTests.cs` | 12 | 10 | | `FakeProvider` |
> | `Salon.UI.Tests/ArchiveTests.cs` | 29 | 10 | 2 | lines 359 to 466 are the mock |
> | `Salon.UI.Tests/PlaneSecondPassTests.cs` | 32 | 10 | 2 | stylesheet and source text; repeats |
> | `Salon.Engine.Tests/CommandRunnerSeamTests.cs` | 17 | 9 | | `TableCommandRunner` |
> | `Salon.Engine.Tests/PartsTests.cs` | 15 | 9 | | fake and template pins |
> | `Salon.UI.Tests/ChatTests.cs` | 57 | 9 | | `chat.js` quoted line by line |
> | `Salon.UI.Tests/OneChatTests.cs` | 69 | 9 | 4 | "gone" tests, ids |
> | `Salon.Providers.ClaudeCode.Tests/TurnTests.cs` | 28 | 9 | 1 | the turn path repeats the step path, with a process each |
> | `Salon.UI.Tests/LayerTests.cs` | 13 | 8 | 9 | declarations; keep contrast |
> | `Salon.Core.Tests/GivenUpViewTests.cs` | 17 | 8 | | one fact a test |
> | `Salon.UI.Tests/PlanePageTests.cs` | 29 | 8 | | repeats `WorldFrameTests` |
> | `Salon.UI.Tests/PlaneThirdPassTests.cs` | 38 | 7 | 60 | generated rows |
> | `Salon.UI.Tests/WorldColumnTests.cs` | 47 | 7 | | repeats, markup equality |
> | `Salon.Core.Tests/PlanWorkflowTests.cs` | 18 | 6 | | role templates copied |
> | `Salon.Core.Tests/AddressTests.cs` | 22 | 6 | 45 | parse rows |
> | `Salon.Core.Tests/AssemblyTests.cs` | 36 | 6 | 15 | `Hold_*` repeat `Build` |
> | `Salon.UI.Tests/BarTests.cs` | 29 | 0 | 22 | rows |
>
> For the move of tier: `Salon.Engine.Tests/DeskRoomTests.cs` (38), `CatalogueTests.cs` (24),
> `ToolQueueTests.cs` (18), `CannotDoTests.cs` (16), `DeskTurnRulesTests.cs` (15), `ToolsTests.cs`
> (15), `RepositoryListTests.cs` (14), `LimitDrivingTests.cs` (13), `StopTaskTests.cs` (11),
> `NamingTests.cs` (11), `AddressEngineTests.cs` (10), `Salon.Host.Tests/DeskTests.cs` (22).
>
> ## The estimate
>
> These are estimates from a partial reading, not counts. Every test's name was read. Bodies were
> read whole in about 110 of 333 files, in part in about 130, and in about 90 files only one or two
> bodies or none; for those the verdict rests on names and on the file's fixtures. No test was run,
> so no time was measured.
>
> | | Now | After | |
> |---|---|---|---|
> | Methods | 4,846 | about 4,300 | about 360 deleted, about 180 merged |
> | Cases | 6,486 | about 5,500 | and about 470 rows thinned |
> | First-tier cases | 5,106 | about 4,650 | about 750 leave, about 300 arrive from the process tier |
> | Process-tier cases | 1,316, and 135 of the contract | about 900 | about 340 move down, about 100 are cut |
> | Slow-tier cases | 62 | about 45 | builds published: about 7, down to 2 or 3 |
>
> By family, methods removed: doubles about 115; wording about 80; markup and stylesheet text about
> 120; constants and shape about 75; duplicates about 180; the rest about 30. By project: UI about
> 255, Engine about 120, Core about 130, Host and the provider about 40.
>
> Where the saving falls: the deletions fall mostly in the first tier, where a test costs
> milliseconds, so they save reading and editing more than time. The time is in the process and
> slow tiers, and comes from the moves and the shared fixtures, not from deleting pins.
>
> About 60 more methods need rewriting from sentences to the data they carry. That is dearer than
> deleting and removes no test.
>
> ## How the tests got this way
>
> What salon and its documents tell an agent about tests, in full:
>
> - `src/Salon.Core/Texts/plan.md:24`, to the planner: "Say what the code does once it is done, in
>   terms a reviewer can hold against the code: what is defined and where, what is refused, which
>   tests cover it." Every step is thus asked to name tests, and the reviewer of the task holds the
>   author to the step.
> - Plans follow it. Twenty-two lines in `docs/salon/plans/` read "Tests cover each." or "which a
>   test holds" or the like: "Tests cover any line or refusal that salon adds." (SAL-PL-18),
>   "Every view keeps to `styles/language.md`, and a test holds it." (`open_steps_triage.md`). A
>   test for each line salon adds is a wording pin by request.
> - `src/Salon.Core/StepLibrary.cs:12` and `:20`, the roles: "Implement the task." and "Review the
>   change against the task. Succeed only if it is correct and complete." Neither says anything of
>   tests. "Complete" with nothing said invites a test for each fact.
> - AGENTS.md: "Run the tests of what you changed", "A test's name says what holds, as a sentence",
>   and of the invariants, "Each says the test that holds it. One held by no test is held by these
>   words alone." It says how to name and tier a test and never when not to write one. The last
>   sentence reads as though a rule without a test were the weaker for it.
> - CLAUDE.md: "Steps are checkboxes that map to verifiable code state." and "A step is ticked only
>   after a fresh-context, read-only agent ... has checked it against the code and given evidence."
>   A test is the cheapest evidence to point at.
> - `docs/salon/design.md` speaks of tests as checks the driver runs and never of what is worth
>   testing.
>
> The files named for a round of work show the same from the other side: each round's list of
> changes was written down as tests, the removals included.
>
> The sources say why an agent does this. It starts from the code and not from a failure, and a
> test that passes on the first run is one that agrees with the code.
>
> ### A rule, proposed
>
> For AGENTS.md, as a section "What to test" after "Build and test":
>
> > Test what a user could meet broken: the person at the page or the command line, an agent
> > given salon's texts and tools, another build reading the same files. A test's expected value
> > comes from what was asked for, never from reading the code.
> >
> > Write no test that restates the code: a constant, a default, the names in a list, the words of
> > a text or label, a record's shape, the markup's nesting or classes, that something removed is
> > gone. Where something outside the code depends on the exact value (a parser, a file another
> > build reads, a tool an agent calls, a script's selector), test it through what depends on it,
> > or say in the test what does.
> >
> > One test for each behaviour and one row for each branch. A fact is asserted in one place. A
> > test of a fake or a made-up scene is no test, unless the same test runs against the real
> > thing. A test starts git, salon or a server only where that is what it tests; the rest use the
> > simulated repository.
> >
> > A change that removes behaviour removes its tests. Fewer tests is no fault in a review.
>
> For `src/Salon.Core/Texts/plan.md:24`, in place of "which tests cover it": "and what a user
> would meet broken that a test is to catch. Name no test for wording, constants or shape."
>
> For the `review` role, one sentence more: "A test that would pass whatever the change did, or
> that only repeats the code, is a finding."
>
> And in AGENTS.md "Invariants", "One held by no test is held by these words alone" is better left
> as it is; the rule above is where the limit belongs.
>
> ## What pulls against the stance
>
> - **Pins are the smaller part.** The human's words suggest tests that restate the project are
>   much of the load. By this reading they are about one test in thirteen. Cutting them is right
>   and will not make the suite much faster.
> - **Prose is the product.** A blanket rule against asserting text would delete several hundred
>   tests of what an agent is told and when. The line is between a sentence salon wrote and a
>   sentence salon chose or built.
> - **Moving 300 tests onto the simulation makes it bear weight.** What holds the simulation to
>   git is the contract suite and `SimulatedVersusGitTests.cs` (3 methods). Before the move, keep a
>   dozen driver tests end to end on real git, or widen the contract. The thinning of the contract
>   suite must merge, not delete.
> - **Deleting text tests of scripts leaves nothing behind in two places.**
>   `Salon.UI.Tests/ChatTests.cs:236` and `:250` quote `chat.js` line by line, which is the weakest
>   kind of test, and no test runs `chat.js` or `tooltip.js`. SAL-PL-16 did this for `bar.js` and
>   `plane.js`; the same is owed here before those two go.
> - **The Beyoncé Rule.** One respected source says to test all you would not want broken. Salon's
>   agents change code they did not write, at speed, and a test is how one agent's intent reaches
>   the next. That argues for keeping behaviour tests that look redundant today, and it is why the
>   estimate above is 15% and not more.
> - **The scans and their self-checks, the fixture's own failure test, the format tests** all look
>   like restating and are the guards that keep other tests honest.
> - **Under-tested, found on the way:**
>   - No test holds that every event type has a discriminator and survives a round trip.
>   - `HungRunTests` and `CommandReaderTests` say their inputs were written by hand, not captured;
>     one captured `dotnet test` output would be worth several of them.
>   - Nothing holds `data-jump` between `chat.js` and the markup.
>   - No test checks that each icon named exists in the icon file.
>   - `Program.Elsewhere`'s list (`src/Salon.Cli/Program.cs:377`) repeats the dispatcher's by hand
>     and lacks rows for `update`, `answer` and `merge`.
>   - `Salon.Engine.Tests/AssembledStartTests.cs:127` asserts only that a result is not null.
>   - `Salon.UI.Tests/MarkdownTests.cs:765` asserts a wall-clock time in the first tier and may
>     fail on a loaded machine.
>
> ## Not read or not checked
>
> - No test and no build was run. No time or memory was measured; costs are inferred from what a
>   test starts. No mutation testing was done, though it is the direct measure of question 1.
> - Bodies not read: about 90 files were classified from test names and one or two bodies. Among
>   them most of the `Plan*` files of `Salon.Engine.Tests`, `WorldViewTests`, `PlanViewTests`,
>   `StateTests`, `CommandBarTests`, `CommandTests`, `FolderTests`, `RepositoryTests`, and the
>   second half of `FeedTests.cs`. Their verdict is "keep" from their names; pins among them are
>   not counted.
> - Rows not read: `TaskNameRulesTests`, `ScopeConfigTests`, `PlanPartsTests`, `WeightsConfigTests`,
>   `RightsConfigTests`. The contract suite was read for about 15% of its bodies.
> - Not checked: that `SimulatedTestRepo` supports every call the 300 moved tests make (a diff for
>   `task_changes`, for one); that `DeskRoom` and `DeskFeed` can be built with no git; how
>   `TestTierTests` would judge the moved classes; whether xunit runs the slow classes side by side.
> - The claim that `SalonJson.Serialize(SalonConfig)` has no caller rests on a search of `src/` for
>   `SalonJson.Serialize(`. That no code reads a given label or sentence rests on like searches,
>   not on reading every file.
> - Product code was opened only where a test asserted a text, constant or attribute.
> - Sources not reached: Google's Testing Blog posts "Change-Detector Tests Considered Harmful"
>   (2015), "Test Behavior, Not Implementation" (2013) and "Prefer Testing Public APIs Over
>   Implementation-Detail Classes" (2015), whose pages gave only titles and comments; Beck's answer
>   on Stack Overflow itself; the text of Khorikov's book, whose four pillars were seen only in a
>   reader's notes; Coplien's original PDF; the ISTQB glossary; Fowler's "Is TDD Dead?" series;
>   Gary Bernhardt; Dan North. No source was found that says a characterisation test is taken down
>   once the rewrite is done; that reading is the reader's.
> - Quotes were returned by a tool that reads a page and answers. None was checked against the raw
>   page, and several are parts of sentences. Check each before quoting it further.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote the plan as `docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md`, left the note for its future owner and described the change. I changed no code, and nothing was built or run.  ## What the plan does - **Rule first (SAL-PL-21a):** it adds a "What to test" section to `AGENTS.md` and matching sentences to salon's planner, reviewer and author texts. - **Cuts:** outside the page they go fixed wording, then constants and shape, then tests of fakes. On the page they go wording and constants, then mock scenes, then markup. Duplicates and extra theory rows come last. - **Git:** engine and host tests that only use git to set themselves up move to the simulated repository. The plan doesn't add a line-by-line merge to the simulation, so tests that need one stay on git and say why. - **Slow tier:** reading the code bears out the finding of about seven builds. The plan aims for three successful publishes and one deliberately failing build. - **Busy machines:** tests that only measure speed are removed, including `A_mint_and_its_commit_are_quick_and_this_is_measured`. - **`SkinSeamTests`:** it checks less than `AGENTS.md` claims, so the plan adds a test and leaves the wording alone. - **Nothing lost:** each cutting step lists what it removed, which test now catches the same fault, and test counts by tier before and after.  ## Waiting on you **Choice 52 of SAL-TK-229** asks about the wording of the testing rule, including whether salon's built-in texts carry it to every repository salon runs. The plan is written as if you pick option a, and SAL-PL-21a waits on your answer. Please check the exact sentences under "The words", which I tightened while writing the plan.  ## Not verified - The research note's counts of tests to cut or move are estimates from samples. No step states them as fact. - I did not re-check most of the test families against the code. I also did not read the theory rows at `InstallTests.cs:433` or any role texts under `src/Salon.Engine/Templates/`. - Whether the commands missing from `Program.Elsewhere` (the note names update, answer and merge) really are missing is left for SAL-PL-21e to check. - `Salon.Host.Tests` does not reference the simulated source control, so SAL-PL-21m has to add that or report that the host can't use it. - I did not run `salon plan check`; that is the next step of this task. | 213713 | c87d529d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - SAL-PL-21j is left unmarked, so medium, but its text is a large step. It asks for a verdict on every test of every `process` class that uses `TestRepo` in `tests/Salon.Engine.Tests` and `tests/Salon.Host.Tests`: 310 `new TestRepo(` calls in 43 files. On top of that it adds helpers to `SimulatedTestRepo` and a `TaskArchive` extension, may add cases to the contract suite and mend `src/Salon.SourceControl.Simulated`, and gathers about a dozen end-to-end driver tests into a new class. That is at least as much as SAL-PL-21c and SAL-PL-21k, which are marked `large`, and far more than SAL-PL-21b. Mark it `large`, or split the audit from the changes to the simulation. - Not a failure on its own: SAL-PL-21a comes before SAL-PL-21b, but the research behind the plan says to add the test that gives `plan.md`'s example lines ("Written on option a.", the question headings) to `PlanQuestions` before the wording tests of `plan.md` go. SAL-PL-21a removes the tests that copy `plan.md`, so it may remove `PlanWorkflowTests.cs:178`, which today is the only hold on that format. "How a deletion is checked" makes SAL-PL-21a keep a test that has no stand-in, but the plan would be clearer if SAL-PL-21a named that test as one to keep until SAL-PL-21b, or if SAL-PL-21b came first. | 198956 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I made two changes to the plan, `docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md`, in response to the review. No code was changed.  - **SAL-PL-21j** is now marked `large`. - **SAL-PL-21a** now has to keep the assertion in `PlanWorkflowTests.cs` that copies the `Texts/plan.md` paragraph on a question's entry. It is the hold on a form salon parses until SAL-PL-21b writes a stand-in. SAL-PL-21a doesn't change that paragraph, so I kept the existing order of the two steps.  **Still open:** Choice 52, the words of the testing rule, has no answer. The plan is still written on option a: the full rule goes in `AGENTS.md`, and salon's planner, plan reviewer, author and reviewer texts get matching sentences that apply in every repository salon runs. It stays under "Open" and holds up SAL-PL-21a, so please answer it before approving the plan.  **Not verified:** I couldn't build or run anything, so `salon plan check` hasn't been run on this attempt by me. The count of seven slow-tier publishes comes from reading the code, and no times were measured. The research note's estimates of how many tests to cut or move are also unverified, and no step relies on them. | 53505 | 4e489b4d |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | failed: - docs/salon/plans/test_tiers_plan.md is a describing document that the plan's Territory line (`src/**, tests/**, AGENTS.md`) leaves out, and no step says it is updated. AGENTS.md sends readers there for the rest of how the test tiers work ("`docs/salon/plans/test_tiers_plan.md` has the rest"). That plan's section D has five open steps (lines 414–422), and SAL-PL-21j, SAL-PL-21k and SAL-PL-21m do the same work in a different way: D1 and D2 move engine and host tests off git; D3 says what stays in `process` is listed in that plan with a reason for each class, where SAL-PL-21k and SAL-PL-21m put the reason in a comment above the mark; D5 says the A3 scan stops letting `TestRepo` through by name, so that only the contract suite and the end-to-end tests use real git, where SAL-PL-21m adds a scan that requires a comment instead. SAL-PL-21's "What is there already" says section D is unfinished, but no step ticks, rewrites or retires D1–D5. Once SAL-PL-21 lands, that document would describe a tier rule the code no longer follows. Fix: add `docs/salon/plans/test_tiers_plan.md` to the Territory, and have SAL-PL-21m (or the step that finishes the move) say that it brings section D into line with what was done. - Checked and found to hold, so no finding: plan.md:24 "which tests cover it"; the `implement`, `implement-contained` and `review` roles in StepLibrary.cs, and that review-plan.md says nothing of tests; design.md quotes none of the changed words (its test lines are at 1016 and 1044); `MergeTrees`, `MergeCommits`, `MergeMarked`, `Conflicts`, `Store.Diff` and the `!` rule in `IgnoreRules`; `new TestRepo(` 310 times in 45 files; `new Driver(` and `new TaskArchive(` in TestTierTests' scan; `SimulatedTestRepoDrivers`; the fixtures of InstallTests and InstallSourceInstalledTests and the seven builds; the named timing tests and their bounds; `Salon.UI.Plane` named outside `Plane/` only in `Pages/PlanePage.razor`; `Elsewhere` in Program.cs; the test names steps a and d rely on. The waits on SAL-PL-19 and SAL-PL-20 match what those plans' steps change (SAL-PL-20a and AGENTS.md, SAL-PL-20c and Program.cs, SAL-PL-19q and tooltip.js through SAL-PL-19s). Steps that share test files are ordered one after another. Choice 52 has no answer and is correctly under Open. | 181984 |  |
| plan | 3 | claude-sonnet-5-5 | passed: I fixed the review's one finding in `docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md`. SAL-PL-21 no longer leaves section D of `test_tiers_plan.md` describing a rule the code won't follow.  - **Territory:** it now includes `docs/salon/plans/test_tiers_plan.md`. - **What is there already:** a new entry says what D1 to D5 ask for, and that all five are unticked. - **SAL-PL-21m:** this step now updates that document:   - "Tiers" states the new rule that a comment above a `process` mark says why the test uses real git.   - D1 and D2 note what was moved and what stayed.   - D3 and D5 are rewritten around that comment, which `TestTierTests` enforces.   - The status lines are brought up to date. - **My choices, recorded in the plan:**   - D4, measuring a thread ceiling for the process tier, stays open. A search found no `xunit.runner.json` in the repository.   - This plan's tasks tick no box in section D, because that document ticks a step only after a reader who didn't build it has checked it.  **Still open:** Choice 52, the wording of the testing rule, has no answer. The plan is written on option a (the rule goes into both `AGENTS.md` and salon's built-in texts), and it holds up SAL-PL-21a. If you choose b, SAL-PL-21a changes only `AGENTS.md` and the planner's "which tests cover it" phrase.  **Not verified:** I couldn't build or run anything, and the plan check runs after this step. The research note's counts of tests to cut or move are estimates, and no step depends on them. | 69340 | 5f4d1c7f |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | failed: - Step SAL-PL-21e: 'the first-tier test also covers any command the dispatcher knows that the list lacks, and the list is mended' does not say what is missing, and the research's claim is partly wrong. `Elsewhere` in `src/Salon.Cli/Program.cs:429-439` already knows `update` and `answer`. The only command the dispatcher knows that `Elsewhere` lacks is `merge`: it is in the address list at `Program.cs:135` and absent from the hand-over arm at `:154`. 'The list is mended' therefore means either nothing or handing `merge` of another build's task to that build. That would change which build merges a task. It was not put to the person, and it contradicts the plan's own choice that 'Gaps the research found elsewhere are left out, beyond those a deletion here depends on'; thinning the slow theory does not depend on it. Either drop the mend, or name `merge` and put it to the person. - Step SAL-PL-21m is unmarked, which makes it the middle size, but its text holds five separate pieces of work. It moves the host's feed tests to the simulation, drops `process` marks from tests that start nothing, shares one repository, tasks and server across `HostTests`, adds a new scan with a made-up source to `TestTierTests`, and rewrites the part 'Tiers', D1, D2, D3, D5 and the status lines of `test_tiers_plan.md`. That is at least as much as SAL-PL-21k, which is marked `large`. Mark it `large` or split it. | 183492 |  |
| plan | 4 | claude-sonnet-5-5 | passed: I mended both findings from review 3 in `docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md`. Nothing was built or tested, and I didn't run `salon plan check`; salon runs it next.  **SAL-PL-21e (slow publishes)** - The step no longer mends the list of commands handed to another build. It only thins the theory, and says which commands the list takes doesn't change. - The gap is now recorded under "The author's choices", in the entry about gaps left out. I checked it in `src/Salon.Cli/Program.cs`: the dispatcher accepts `merge` with a task's address, but `Elsewhere` doesn't take it. `update` and `answer` are already handled.  **SAL-PL-21m (host tests)** I split it into four steps, each ordered after the one before:  \| Step \| Work \| Size \| \|---\|---\|---\| \| `m` \| Move host tests to the first tier, including dropping `process` marks from tests that start nothing, and comment any that still use `TestRepo` \| unmarked \| \| `u` \| Share one fixture among the `HostTests` tests that write nothing \| small \| \| `v` \| Add the `TestTierTests` check that a use of `TestRepo` says why \| small \| \| `w` \| Bring `test_tiers_plan.md` into line with the code \| small \|  - I kept moving tests and dropping marks together in `m`, since both move host tests to the first tier, although the review counted them separately. - `r` now waits on `v` and `q`, and the final gate `t` waits on `s` and `w`. - References in "The author's choices" and in `q` now name the new steps. The new letters sit after `m`, so they aren't in alphabetical order in the document.  **Choice 52:** it stands under "Decided" with option a, and "Open" reads "Nothing." I also removed a leftover mention of "Open" from step `a`.  I replaced the note for the plan's owner to match. | 89565 | 5992febf |
| check | 4 | driver | passed: checks passed | 0 |  |
| review | 4 | claude-opus-5-5 | passed: pass | 102330 |  |

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0
- check attempt 4: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1
- plan attempt 2: `plan_note` 1
- plan attempt 3: `plan_note` 1
- plan attempt 4: `plan_note` 1

## Session compressions

- plan attempt 1: 1

## Loops

- review back to plan, iteration 1
- review back to plan, iteration 2

## Escalations

- review: Loop limit of 2 used up

## What the human did

- after review escalated, had plan run again: Mend the two findings of review 3 and nothing else. SAL-PL-21e: drop the mend of the list of commands handed to another build; the step thins the theory only, and the gap about merge goes under what the plan leaves out. SAL-PL-21m: split it into steps of one piece of work each, ordered with after where they share files, or mark it large if it cannot be split. Choice 52 was answered with option a on 2026-12-05: see that it stands under Decided with nothing left under Open.

## Friction

- nothing new: plan attempt 2: changed no file that its earlier attempts had not; 53505 weighted tokens
- nothing new: plan attempt 3: changed no file that its earlier attempts had not; 69340 weighted tokens
- stopped: review attempt 3: escalated: "Loop limit of 2 used up"
- waited: review attempt 3: the escalation stood 1 h 28 min until it was acted on
- waited: 10 min in all to start or for the machine's resources
- went round: plan attempt 4: reached 4 attempts by loops, send-backs and retries, the 4th being attempt 4; 89565 weighted tokens
- nothing new: plan attempt 4: changed no file that its earlier attempts had not; 89565 weighted tokens
- went round: check attempt 4: reached 4 attempts by loops, send-backs and retries, the 4th being attempt 4; 0 weighted tokens
- went round: review attempt 4: reached 4 attempts by loops, send-backs and retries, the 4th being attempt 4; 102330 weighted tokens

## Files reported changed

- `docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md`
