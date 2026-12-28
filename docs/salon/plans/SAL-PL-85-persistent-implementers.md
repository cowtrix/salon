# Persistent implementers: a sent-back author keeps its session

When a check, a review or the person sends an author back, it goes on in the session it had
instead of starting with no memory. A large session is compressed first. A trial then measures
whether this pays.

SAL-TK-884, which the person approved on 25 December 2026, records their request of that day:
"persistent implementer agents, so that iteration can occur within a consistent context,
hopefully speeding up implementation and reducing token count. The persistent implementer would
have its own compression loop, to prevent a huge build-up of context."

Territory: src/**, tests/**, docs/salon/README.md, docs/salon/manual/architecture.md, docs/salon/manual/commands.md, docs/salon/manual/providers.md, docs/salon/manual/session-trial.md, docs/salon/manual/workflows.md

Icon: ♻️

## What is there already

- `ClaudeCommand.Arguments` in `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs` gives a step
  `--no-session-persistence`. `TurnArguments` begins a conversation's session with `--session-id`
  and continues it with `--resume`. Both pass `--disable-slash-commands` and, where `compressAt`
  is set, `--autocompact` at no less than 100,000 (`CompressFloor`).
- `StepRequest` in `src/Salon.Providers.Abstractions/IAgentProvider.cs` has no session.
  `ISessionCompressor.CompressAsync` takes a session id and a cancellation token, and nothing
  implements it. Claude Code and the fake provider declare `Resume`. Codex does not.
- `ClaudeStream` in the Claude Code adapter already reads the session's size (`SessionTokens`),
  how long its cache writes are kept (`KeptFor`) and the fresh tokens of the first call
  (`FirstCallFresh`) into `AgentUsage`. `Driver.RunOnProviderAsync` drops all three, and
  `UsageReported` in `src/Salon.Core/Events.cs` has no such fields. `TurnUsage` has them.
- `ClaudeStream` adds the tokens written to the cache into `AgentUsage.InputTokens`. No log
  says how many tokens were written to the cache, or how many for five minutes and how many
  for an hour.
- `Driver.RunStepAsync` makes a working copy with a random name for every attempt, and a scratch
  folder beside it, and removes both at the end of the attempt.
- `PromptBuilder.Build` in `src/Salon.Core/PromptBuilder.cs` gives every attempt the whole
  prompt. It gives a later review its earlier verdicts (`EarlierReviews`).
- `ConversationHost.TurnAsync` begins a new session after a lost one, after a change of
  provider, and for a large session whose cache has expired.
- `PlanBranches.TakeIn` in `src/Salon.Engine/PlanBranches.cs` merges the repository's branch
  into a plan's branch.
- An author attempt's work is committed when it succeeds, when it asks its questions, and when
  it is stopped at its time. An attempt interrupted, or stopped by a usage limit, is begun
  again from its base commit.
- `salon measure` (`src/Salon.Cli/MeasureCommand.cs`) counts first implement attempts of the
  `reviewed` workflow, and with `--turns` the turns of conversations. It counts no repeat
  attempt.
- Weighted tokens (`Spending` in `src/Salon.Core/Spending.cs`) leave out cache reads, and count
  an output token as they count an input token.

## What the provider's documents say

Read on 25 December 2026. They are the provider's words, not yet seen to hold in salon's runs.

- <https://code.claude.com/docs/en/agent-sdk/slash-commands.md>: "To run a command, start your
  prompt string with `/<name>`", with `/compact` as an example. A command it does not know is
  sent to the model "as an ordinary message".
- <https://code.claude.com/docs/en/context-window.md>: `/compact` takes instructions, and "The
  summary keeps what you choose". No way to set the size compressed to was found.
- <https://code.claude.com/docs/en/prompt-caching.md>: a `-p` run keeps its cache for "One
  hour" on a subscription within the plan's usage, and "Five minutes" with an API key or past
  the limit. "In Claude Code, the cache is effectively scoped to one machine and directory."
  A summary of an expired session "reprocesses that history as uncached input".
- <https://claudeanswers.com/sessions/session-not-found/>, an unofficial reference: from
  version 2.1.223 a session is found by its id from any folder, and transcripts are deleted
  after 30 days by default.

They do not say whether `--disable-slash-commands` bars `/compact`.

## Decided

The first entries are quoted from SAL-TK-884, approved by the person on 25 December 2026. The
entries headed "Choice" are the person's answers to questions of that task.

- **First stage, within one task.** "Where a check, a review or a person sends an author back,
  the author goes on in its session."
- **When it is compressed.** "A small session is left as it is. A larger one is compressed
  between attempts, and only once the work was sent back."
- **What compression keeps.** "decisions and their reasons, what was tried and failed, which
  files matter and the open findings, not the contents of files."
- **The limit during an attempt.** "The limit during an attempt (`compressAt`, 200000 in
  docs/salon/salon.json) stays."
- **How compression is asked for.** "The plan finds out first whether Claude Code can be asked to
  compress a headless session and be told what to keep. If not, a handover note begins a new
  session."
- **When it starts fresh.** "A lost or expired session, or a changed model or provider, starts
  fresh as now."
- **The trial.** "a measured trial that compares fresh, kept, and kept with compression: cost
  with cache reads counted, time, and how often the next review passes. It ends at a gate where
  the user decides on the figures."
- **The second stage.** "only if the first pays: an author carried across the steps of a plan."
- **Choice 125 of SAL-TK-884: What counts as paying.** cowtrix, 2026-12-25, took option b,
  "Time must fall, money may rise a little": persistent implementers pay "if repeat attempts
  take clearly less time, cost with cache reads counted rises by no more than a tenth, and the
  next review passes no less often." cowtrix added: "Correct one figure in the plan: a token
  read from the cache costs a twentieth of a fresh one for Claude Sonnet 5.6, not a tenth.
  Anthropic's pricing page (platform.claude.com/docs/en/about-claude/pricing) gives, for a
  million tokens: input 2 dollars, cache write 2.50 for five minutes or 4 for an hour, cache
  read 0.10, output 10. Have the measure count cache writes at their own price too, and not
  only cache reads, since how long a step's cache is kept changes what a write costs."
- **Choice 126 of SAL-TK-884: The session size from which to compress.** cowtrix, 2026-12-25,
  took option a, "Choose once sizes are recorded": "The plan records session sizes first, then
  puts the line to you with the figures. Building the compression waits for your answer."
- **Choice 127 of SAL-TK-884: How the trial is run.** cowtrix, 2026-12-25, took option a, "On
  your ordinary tasks": "A new setting in salon.json turns the trial on, and salon draws each
  task's arm from its id. No extra spend; some days at about 25 repeat attempts a day. Two
  tasks in three run the new behaviour meanwhile."
- **SAL-PL-85f: Compression line.** Option d (cowtrix, 2026-12-28): "150,000 tokens". Leads to: Only
  sessions that near `compressAt` are compressed; little detail is lost, and the third arm may take
  weeks to fill

## The author's choices

Each may be overruled at approval.

- **Reviewers stay fresh.** A reviewer that remembers its verdict may check only its own
  findings, and a later review is already given its earlier verdicts. The request was for
  implementers.
- **Every author step is covered**, plans' and documents' too. The task says "an author", and
  the mechanism is one. The trial's figures count implementers only.
- **A session is kept only after an attempt whose work salon committed.** So a discarded
  attempt (a scope violation, a failed run) and an interrupted one are followed by a fresh
  start. Its session would remember work that is gone.
- **A time-out and an answered question keep the session.** Both leave the work committed.
- **An expired session starts fresh**, as "Decided" says. A session has expired where the time
  its cache is kept (`KeptFor`) has passed since the attempt before ended. Where the provider
  reports no such time, the session has not expired. A conversation gives up an expired session
  only where it is large; an author does so at any size. So a cache kept for five minutes would
  start many sent-back authors fresh, and SAL-PL-85a finds how long it is kept.
- **A stuck author starts fresh.** This is the main risk: an author that remembers its
  reasoning defends a wrong approach. So an attempt that went on in its session and was sent
  back again is followed by a fresh one, and so is an attempt the person retries after an
  escalation. The trial shows the risk in the share of next reviews passed, the steps that
  reach their loop's limit, and findings given again.
- **A change of effort keeps the session.** A change of model or provider does not.
- **Each attempt still has its own tool endpoint.** The endpoint is given on the run's command
  line, as a conversation's turn is given one, and the tools keep their names.
- **No size to compress to is set.** The task suggested 15,000 to 20,000, and no way to ask
  for a size was found. The words say what to keep.
- **The compression line is a constant in the code**, not a new setting.
- **Sizes gather until 50 sent-back implement attempts have one**, about two days at the rate
  of choice 127, before the line is put to you.
- **The working copy of a step keeps its path.** Claude Code's cache is scoped to the folder,
  an older version finds a session only from its folder, and the session remembers paths.
  Salon's file tools take relative paths. Where the folder cannot be made again, the attempt
  gets another and a fresh session.
- **A session outlives a restart of salon.** Its id is in the task's log and its folder is
  derived from the task and the step. Salon removes it when the task is approved, rejected,
  declined or abandoned, and when a step gives it up for a fresh one.
- **A continued author is not given again what its session holds unchanged.** That is the
  standing text, role, context files, task, addresses, the instructions for the tools and the
  text of its last account. It is still told that its new last message replaces the one
  before. Everything else is given as now, the board's posts among it, as SAL-CN-14 gives
  them to each attempt afresh. A compressed one is given the whole prompt's text again, the
  last account included, as a summary may have dropped any of it.
- **One setting, `authorSessions` in `salon.json`:** `fresh` (the default, as now), `kept`,
  `compressed`, or `trial`, which draws a task's arm from its id as choice 127 says.
- **Cost is counted in fresh input tokens.** A fresh input token counts 1, a cache write 1.25
  for five minutes or 2 for an hour, a cache read 0.05 and an output token 5, from the prices
  under choice 125. Each model's figure is then weighted as budgets weigh it. The four shares
  are options of `salon measure`, as other models may be priced otherwise.
- **"Clearly less time" is read as a median at least a fifth lower** than the fresh arm's, for
  sent-back attempts, compression included. The gate shows every figure, and you decide.
- **The trial's size and cost.** At least 30 sent-back attempts an arm shows only a large
  difference: a pass rate from 30 is uncertain by some 15 to 18 points each way. So "no less
  often" compares the shares as they come. On ordinary tasks nothing is run twice, so the
  extra cost is the compression calls and whatever an arm costs above fresh. SAL-TK-884 gives
  234 repeat attempts of implementers in the logs since 16 December, a figure not counted again
  here. At that rate, 90 should take at least four days.
- **Step A2 of `docs/salon/plans/observed_fixes_plan.md` is not taken over.** It asks that an
  interrupted attempt be taken up again. That needs its working copy kept and the attempt not
  rewound, which sending back does not. A2 can build on the session ids this plan records.
- **The trial is not ordered against SAL-PL-60c.** Arms run at the same time, so a change in
  what authors read falls on all three alike, and the measure names the builds of each arm's
  attempts. SAL-PL-60 shares `Events.cs`, `IAgentProvider.cs`, `MeasureCommand.cs`,
  `architecture.md`, `commands.md` and `workflows.md`; SAL-PL-79 shares `commands.md` and `Program.cs`, and
  SAL-PL-79h lists all of `src/Salon.Cli/**`. These are merged as they land.
- **Why this is not what SAL-PL-83 dropped.** It dropped compressing before a wait, as salon
  could not tell which turn a wait follows nor say what the summary keeps. Here the work has
  been sent back, so a turn is certain, and the words are salon's. It dropped a lower
  `compressAt` for the floor of 100,000, which is on `--autocompact`. Whether the floor holds
  for `/compact` is for SAL-PL-85a.

## The second stage

Nothing of it is built by this plan. If the trial pays and you choose it at SAL-PL-85q, a second
plan is written. The second plan would change this:

- `docs/salon/design.md` says "The plan is the memory between tasks. Each task starts fresh."
  The plan would stay the record of what is meant and done. A step's author could in addition
  begin from the session of the author of the step it waits on.
- Only a step that waits on one author step of the same plan, with the same provider and model,
  could do so. Steps that run side by side cannot share one session, so the plan would have to
  say which of them takes it, or whether a session can be copied.
- The session's folder would belong to the plan, not the task.
- A lost session would change nothing: the task starts from the plan, as now.
- Reviewers stay fresh.

## The probe

SAL-PL-85a runs this in PowerShell, on the machine and account that run salon's tasks. Put the
implementer's model in place of `<model>`. The probe costs some tens of thousands of tokens.

The first line removes the API key and token from this shell alone, as salon removes them from
Claude Code's runs (`ClaudeCommand.Dropped`), so that the probe is charged and cached as a step
is. Where salon runs with `SALON_CLAUDE_USE_API_KEY` set to 1, leave that line out.

```powershell
Remove-Item Env:ANTHROPIC_API_KEY, Env:ANTHROPIC_AUTH_TOKEN -ErrorAction SilentlyContinue
$id = [guid]::NewGuid().ToString()
$f = '-p','--output-format','stream-json','--verbose','--restricted','--permission-prompts','none','--strict-mcp-config','--disable-slash-commands','--model','<model>'
mkdir $env:TEMP\probe-a, $env:TEMP\probe-b
cd $env:TEMP\probe-a
"Remember the word heron. Write twenty numbered facts about herons." | claude @f --session-id $id
"Write twenty more." | claude @f --resume $id
cd $env:TEMP\probe-b
"What was the word?" | claude @f --resume $id
cd $env:TEMP\probe-a
"/compact Keep only the word. Drop the facts." | claude @f --resume $id
"What was the word, and what was fact seven?" | claude @f --resume $id
Get-ChildItem $env:USERPROFILE\.claude\projects -Recurse -Filter "$id.jsonl"
claude --version
```

## Open

SAL-PL-85a finds these out. The plan's owner then puts the findings into new lines for
SAL-PL-85g and SAL-PL-85k, which wait on them.

- Whether the run from the second folder knows the word.
- Whether the `/compact` run prints a `compact_boundary` line with the trigger `manual`. If it
  answers as to an ordinary message or says it is not available, run it again without
  `--disable-slash-commands`.
- Whether the resumed runs report `cache_read_input_tokens`, and whether `cache_creation`
  names one hour or five minutes.
- Where the session's file is, and the version of Claude Code.

## Steps

- [x] [[a]] {human, spends} **Probe Claude Code's sessions.** The person runs the commands under "The probe" and gives the output to this plan's owner. The owner proposes with `propose_change` new lines for SAL-PL-85g and SAL-PL-85k that say whether a session is continued from another folder, whether `/compact` with instructions works in a headless run with and without `--disable-slash-commands`, how long the cache is kept, and where the session's file is. Where the cache is kept for five minutes only, the owner also tells the person that many sent-back authors would start fresh. The person approves the change and only then marks SAL-PL-85a done, so that SAL-PL-85g does not start without the findings.
- [x] [[b]] {by SAL-TK-886; large} **Record session size and cache writes.** `AgentUsage` gains the tokens written to the cache, those kept five minutes and those kept an hour apart, which `ClaudeStream` reads from the provider's `cache_creation` and the fake provider can give. `UsageReported` in `src/Salon.Core/Events.cs` gains the two, and `SessionTokens`, `KeptFor` and `FirstCallFresh`, and `Driver.RunOnProviderAsync` fills all five from `AgentUsage`. `InputTokens` still includes the written tokens, so budgets count as before. A log written before reads as before, with none of the five, and a missing count is not read as zero. `TaskState` holds, for each step, the last size and when it was reported. Tests with the fake provider catch a size or a write that does not reach the log, an adapter test catches an hour's write counted as five minutes', and a test catches an old log that no longer reads. `docs/salon/manual/architecture.md` names the new fields and `providers.md` says what an adapter reports.
  - Files: `src/Salon.Providers.Abstractions/IAgentProvider.cs`, `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`, `src/Salon.Providers.Fake/FakeProvider.cs`, `src/Salon.Core/Events.cs`, `src/Salon.Core/TaskState.cs`, `src/Salon.Engine/Driver.cs`, `tests/Salon.Engine.Tests/SessionSizeTests.cs`, `tests/Salon.Providers.ClaudeCode.Tests/**`, `docs/salon/manual/architecture.md`, `docs/salon/manual/providers.md`
- [x] [[c]] {after b; by SAL-TK-888; large} **Measure repeat attempts.** `salon measure --attempts` reports the attempts of steps whose role is `implementer`, first and repeat apart: their number, median fresh input tokens, tool calls and minutes, median session size where recorded, the share of weighted tokens that repeats took, how many repeats began within an hour of the attempt before, and the share of files a first attempt read that an earlier step of its task had read. The report also gives the share of repeat attempts whose attempt before ended with a session at or over each of 50,000, 75,000, 100,000 and 150,000 tokens. The report names the builds that each group's starts record (`StepStarted`), and `--build` selects builds, as for the compression measure. The report gives cost in fresh input tokens, with cache reads, both kinds of cache write and output each counted at its own share, as "The author's choices" sets out, with the options `--cache-read-share` (0.05), `--cache-write-share` (1.25), `--cache-hour-write-share` (2) and `--output-share` (5). A log with no record of writes counts them as fresh input, and the figure is marked as too low. `--turns` also gives the median size of a compressed session of owners and of Desks at the end of that turn. The counting is in a new `src/Salon.Core/AttemptMeasure.cs`, after `CompressionMeasure`. Tests on written logs catch a repeat counted as a first attempt, a restarted attempt counted twice, a missing size counted as nothing and a cache write priced as a fresh token where the log records the write. "Measuring compression" in `commands.md` gains a section for the figures.
  - Files: `src/Salon.Cli/MeasureCommand.cs`, `src/Salon.Cli/Program.cs`, `src/Salon.Core/AttemptMeasure.cs`, `src/Salon.Core/TurnMeasure.cs`, `tests/Salon.Core.Tests/AttemptMeasureTests.cs`, `docs/salon/manual/commands.md`
  - Same file: `SAL-PL-79h` lists `src/Salon.Cli/**` for start at logon, which is an option of `salon serve`. This step changes what `salon measure` takes and prints, and its usage in `Program.cs`.
  - Same file: the steps of SAL-PL-78 and SAL-PL-79 that change `Program.cs` change other commands than `measure`. The steps of SAL-PL-79 that change `commands.md` write under other headings.
- [x] [[d]] {after c; gate} **Sizes and cache writes are recorded.** The person merges the recording and the measure, so that figures gather from ordinary tasks once a build that holds them is installed.
  - Read: account of SAL-PL-85b
  - Read: account of SAL-PL-85c
- [x] [[e]] {after d; human} **Gather the session sizes.** The person installs a build that holds SAL-PL-85b and SAL-PL-85c, lets ordinary tasks run until 50 sent-back implement attempts have the size of the attempt before recorded, runs `salon measure --attempts`, and gives the output to this plan's owner.
- [x] [[f]] {after e; choice} **Compression line.** From what session size is a sent-back author's session compressed before it goes on? The figures of SAL-PL-85e give the share of sent-back sessions at or over each size offered.
  - a) 50,000 tokens | The most sessions are compressed and the trial's third arm fills soonest; more detail is lost, and summaries are paid where they save least | Small: a figure to change, but the trial's figures hold for the old one
  - b) 75,000 tokens | More sessions are compressed than at 100,000 and fewer than at 50,000, with detail lost and the trial's third arm filled to match | Small: a figure to change, but the trial's figures hold for the old one
  - c) 100,000 tokens | The task's suggestion; fewer sessions are compressed and the third arm fills more slowly | Small: a figure to change, but the trial's figures hold for the old one
  - d) 150,000 tokens | Only sessions that near `compressAt` are compressed; little detail is lost, and the third arm may take weeks to fill | Small: a figure to change, but the trial's figures hold for the old one
- [x] [[g]] {after a, b; by SAL-TK-889; large} **Adapters keep a step's session.** `StepRequest` gains an optional session: its id and whether this run begins it. `ClaudeCommand.Arguments` then passes `--session-id` or `--resume` in place of `--no-session-persistence`, and reports `AgentSessionLost` for a session it no longer has. A step given no session runs as now. The probe of SAL-PL-85a, with Claude Code 2.1.358, found that `--resume` finds a session by its id from its own folder and from another, so the adapter does not refuse a session for its folder. The probe's runs wrote their cache for one hour, on a subscription within its usage, and the provider's documents say five minutes past that limit, so the adapter reports the time each run gives (`KeptFor`) and assumes none. A provider with `Resume` honours the session and offers a way to remove one by id. Claude Code keeps a session in `<user profile>/.claude/projects/<folder path with separators turned to dashes>/<id>.jsonl`, and a compressed one also has a folder `<id>` beside that file. Removing a session removes both, finds them by the id under any folder of `projects`, touches nothing of another id, and is no error where nothing is left. The fake provider keeps and removes sessions too. A provider without `Resume` is given none. Contract tests in `tests/Shared/AdapterContractTests.cs` catch a continued step that begins anew and a lost session not reported. Adapter tests catch a removed session's file or folder left behind, and another session's removed. `docs/salon/manual/providers.md` says these duties.
  - Files: `src/Salon.Providers.Abstractions/IAgentProvider.cs`, `src/Salon.Providers.ClaudeCode/**`, `src/Salon.Providers.Fake/FakeProvider.cs`, `tests/Shared/AdapterContractTests.cs`, `tests/Salon.Providers.ClaudeCode.Tests/**`, `tests/StubClaude/**`, `docs/salon/manual/providers.md`
- [x] [[h]] {by SAL-TK-887} **Words for a continued author.** `PromptBuilder` gains a second method for an author going on in its session. The method leaves out of the whole prompt only the standing text, the role, the context files, the task, the plan's and concept's addresses, the instructions for the tools and for the report, and the text under "Your account last time". Every other part that `Build` gives an author is given as now, among them the notes, why the work was sent back with its failed checks, files put back, a conflict, a stop at its time, answers, the board's posts, input results, commits and the time. A template `src/Salon.Core/Texts/continued-attempt.md` adds what is new: the files that differ from what the author left (passed in by the caller), that the scratch folder is empty and nothing built before is there, that the author must describe its change and report again, and that its new last message takes the place of the one before and must stand whole. Where the caller says the session was compressed, the method gives the whole prompt, the last account included, and the template's words. Tests catch a send-back reason left out, a board post made since the last attempt left out, and a compressed author not given its task or its last account. The account quotes the template whole.
  - Files: `src/Salon.Core/PromptBuilder.cs`, `src/Salon.Core/Texts/continued-attempt.md`, `tests/Salon.Core.Tests/ContinuedPromptTests.cs`
- [x] [[j]] {after g, h; by SAL-TK-893; large} **An author goes on in its session.** With `authorSessions` set to `kept` in `salon.json` (`fresh`, the default, is as now), a new `src/Salon.Core/StepSessions.cs` decides for each author attempt whether to go on or begin fresh, and why, by the rules under "The author's choices". `StepStarted` records the session id, whether it went on, and why not. The driver makes the step's working copy at the same path each attempt, gives `PromptBuilder` the continued words and the files that differ between the commit the last attempt left and the new base, and on a lost session records it and runs the attempt once more, fresh, with the whole prompt. The driver removes sessions when the task is over. Tests with the fake provider catch an interrupted, discarded or expired session being continued, a session continued on another model or after a second send-back, and one left after the task ends. A new section "An author that goes on" in `architecture.md` says the rules and the setting. The step also changes, under "What a step is given", the sentence that says every attempt starts a session of its own with no memory of another, and the numbered list of what a prompt holds, so that both say what an author that goes on is not given again. The step rewrites the paragraph of `workflows.md` that begins "An author run again" to say that every such author is told its last message takes the place of the one before, that one which starts fresh is given its own result under "Your account last time", and that one which goes on in its session is not given that result again, as the session holds it.
  - Files: `src/Salon.Core/StepSessions.cs`, `src/Salon.Core/Events.cs`, `src/Salon.Core/TaskState.cs`, `src/Salon.Core/SalonConfig.cs`, `src/Salon.Core/SalonJson.cs`, `src/Salon.Engine/Driver.cs`, `tests/Salon.Engine.Tests/AuthorSessionTests.cs`, `tests/Salon.Core.Tests/StepSessionsTests.cs`, `docs/salon/manual/architecture.md`, `docs/salon/manual/workflows.md`
- [x] [[k]] {after f, j; by SAL-TK-1101; large} **Compress a large session first.** With `authorSessions` set to `compressed`, an author that was sent back with a session at or over the line that SAL-PL-85f chose has the session compressed before the attempt, with words from a template `src/Salon.Core/Texts/keep-on-compression.md` that ask to keep decisions and their reasons, what was tried and failed, the files that matter and the open findings, and no contents of files. SAL-PL-85a found that `/compact` followed by words works in a headless run only without `--disable-slash-commands`. So `ISessionCompressor.CompressAsync` takes those words and what else the run needs, and gives the run's events, and the Claude Code and fake adapters implement it. The Claude Code adapter resumes the session with `/compact` and the words, and leaves `--disable-slash-commands` out of that run alone. A compression counts as done only where the run prints a `compact_boundary` line, since a refused `/compact` ends with exit code 0 and no error. `AgentSessionCompressed` and `SessionCompressed` gain the size after, from `post_tokens`, as the last exchange may be kept whole whatever the words say. The call's tokens are counted on the task. The `usage` of its result line is all zeros, so they are the difference between that line's `modelUsage`, which adds up over the session, and the totals of the session's run before, which `UsageReported` records from this step on. Where the totals before are not known, the call's usage is marked as a lower bound (`AtLeast`). The compression writes its own cache for five minutes, which is priced as such and is not taken as the time the session's cache is kept. A compression that fails is recorded by a new event in `src/Salon.Core/Events.cs`, with the step, the attempt and the reason, and the author goes on uncompressed. Tests catch a small session compressed, a refused `/compact` taken as done, a failure that stops the step, a call whose tokens are not counted or are counted with the session's earlier ones, and another run given slash commands. The section "An author that goes on" in `architecture.md` gains the value `compressed`, the line and what happens when a compression fails, and the sentence under "Providers" that says Claude Code runs with its slash commands off names this one exception. The paragraph of `workflows.md` that begins "An author run again" gains that a compressed author is given its own result again. `providers.md` says what an adapter must do for `CompressAsync`. The step also mends two things SAL-PL-85j left. A `GateSentBack` that salon makes by itself because a person's reply is not yet in the plan does not count as a send-back when `StepSessions.cs` decides whether an author is stuck, as an answered question keeps the session. The files an author that goes on is told have changed leave out the task's own records under `docs/salon/tasks/`, which salon commits. Tests catch both, and also a session left with the provider that made it after the step moved to another, and a removal that throws and fails the task.
  - Files: `src/Salon.Core/StepSessions.cs`, `src/Salon.Core/Events.cs`, `src/Salon.Core/TaskState.cs`, `src/Salon.Core/PromptBuilder.cs`, `src/Salon.Core/Texts/keep-on-compression.md`, `src/Salon.Engine/Driver.cs`, `src/Salon.Core/SalonJson.cs`, `src/Salon.Providers.Abstractions/IAgentProvider.cs`, `src/Salon.Providers.ClaudeCode/**`, `src/Salon.Providers.Fake/FakeProvider.cs`, `tests/Salon.Engine.Tests/CompressedSessionTests.cs`, `tests/Salon.Engine.Tests/AuthorSessionTests.cs`, `tests/Salon.Core.Tests/StepSessionsTests.cs`, `tests/Salon.Providers.ClaudeCode.Tests/**`, `tests/StubClaude/**`, `docs/salon/manual/architecture.md`, `docs/salon/manual/providers.md`, `docs/salon/manual/workflows.md`
- [x] [[m]] {after k; by SAL-TK-1104; large} **Trial arms, measured apart.** With `authorSessions` set to `trial`, salon draws each task's arm (fresh, kept or compressed) from the task's id, a third to each, and each author attempt records its arm in its `StepStarted`, which `Driver.cs` fills. `salon measure --attempts` gives for each arm: the builds, sent-back attempts, those that went on in a session, those over the line, cost as SAL-PL-85c counts it and weighted tokens beside it, compression calls, median minutes with the compression included, the share whose next review passed, steps that reached their loop's limit, and findings whose title repeats one of the review before, which undercounts repeats. An attempt is counted in its task's arm even where it began fresh. Tests catch an attempt counted in another arm, a task whose attempts are spread over arms and a compression call left out of its arm's cost. `commands.md` says the figures and `architecture.md` the setting's value. The step makes `docs/salon/manual/session-trial.md`, which says the arms and how they are measured and has an empty heading "What the trial showed", and gives the file a row under "The manual" in `docs/salon/README.md`.
  - Files: `src/Salon.Core/StepSessions.cs`, `src/Salon.Core/Events.cs`, `src/Salon.Core/AttemptMeasure.cs`, `src/Salon.Core/SalonJson.cs`, `src/Salon.Engine/Driver.cs`, `src/Salon.Cli/MeasureCommand.cs`, `tests/Salon.Core.Tests/AttemptMeasureTests.cs`, `tests/Salon.Core.Tests/StepSessionsTests.cs`, `docs/salon/manual/commands.md`, `docs/salon/manual/architecture.md`, `docs/salon/manual/session-trial.md`, `docs/salon/README.md`
  - Same file: `SAL-PL-79h` lists `src/Salon.Cli/**` for start at logon, which is an option of `salon serve`. This step changes what `salon measure` prints, and writes under its heading in `commands.md`.
- [x] [[n]] {after m; gate} **Persistent implementers, built.** The person merges the build and reads what a continued author is told.
  - Read: `docs/salon/manual/architecture.md`, "An author that goes on"
  - Read: account of SAL-PL-85h
  - Read: account of SAL-PL-85j
  - Read: account of SAL-PL-85k
- [ ] [[p]] {after n; human} **Run the trial of kept sessions.** The person installs the build, sets `authorSessions` to `trial` in `docs/salon/salon.json`, and lets ordinary tasks run until each arm holds at least 30 sent-back implement attempts, and the compressed arm at least 20 at or over the line. The person then runs `salon measure --attempts` and puts its output, with the date, the builds and the version of Claude Code, under the heading "What the trial showed" of `docs/salon/manual/session-trial.md`, committed to the repository's branch.
- [ ] [[q]] {after p; gate} **The trial of kept sessions.** The person reads the figures for the three arms and decides. Persistent implementers pay where sent-back attempts take clearly less time, cost with cache reads counted rises by no more than a tenth, and the next review passes no less often.
  - Read: `docs/salon/manual/session-trial.md`, "What the trial showed"
- [ ] [[r]] {at q; choice} **How authors run from now.** Which of the three is salon's way on this repository after the trial?
  - a) Kept and compressed | `authorSessions` is `compressed`; a large session costs one summary each time it is sent back | Small: change the setting
  - b) Kept | `authorSessions` is `kept`; no summary is paid and no detail is lost, and sessions grow to `compressAt` | Small: change the setting
  - c) Fresh | As before this plan; the code stays unused until a later plan removes it | Nothing
- [ ] [[s]] {at q; choice} **Carry an author across plan steps.** Is an author carried across the steps of a plan to be planned, as "The second stage" sets out?
  - a) Plan it | The person asks for a second plan; `docs/salon/design.md` would change what it says of each task starting fresh | The planning, until something is built
  - b) Leave it | This plan ends with the first stage | Nothing: it can be asked for later
- [ ] [[t]] {after q, r, s; human} **Set authorSessions as chosen.** The person sets `authorSessions` in `docs/salon/salon.json` as SAL-PL-85r chose, and where SAL-PL-85s chose a second plan asks the Desk for it.
