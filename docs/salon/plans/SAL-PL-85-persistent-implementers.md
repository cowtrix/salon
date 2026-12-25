# Persistent implementers: a sent-back author keeps its session

When a check, a review or the person sends an author back, it goes on in the session it had
instead of starting with no memory. A large session is compressed first. A trial then measures
whether this pays.

SAL-TK-884, which the person approved on 25 December 2026, records their request of that day:
"persistent implementer agents, so that iteration can occur within a consistent context,
hopefully speeding up implementation and reducing token count. The persistent implementer would
have its own compression loop, to prevent a huge build-up of context."

Territory: src/**, tests/**, docs/salon/manual/architecture.md, docs/salon/manual/commands.md, docs/salon/manual/providers.md, docs/salon/manual/session-trial.md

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
- `Driver.RunStepAsync` makes a working copy with a random name for every attempt, and a scratch
  folder beside it, and removes both at the end of the attempt.
- `PromptBuilder.Build` in `src/Salon.Core/PromptBuilder.cs` gives every attempt the whole
  prompt. It gives a later review its earlier verdicts (`EarlierReviews`).
- `ConversationHost.TurnAsync` begins a new session after a lost one, after a change of
  provider, and for a large session whose cache has expired.
- An author attempt's work is committed when it succeeds, when it asks its questions, and when
  it is stopped at its time. An attempt interrupted, or stopped by a usage limit, is begun
  again from its base commit.
- `salon measure` (`src/Salon.Cli/MeasureCommand.cs`) counts first implement attempts of the
  `reviewed` workflow, and with `--turns` the turns of conversations. It counts no repeat
  attempt.
- Weighted tokens (`Spending` in `src/Salon.Core/Spending.cs`) leave out cache reads.

## What the provider's documents say

Read on 25 December 2026. They are the provider's words, not yet seen to hold in salon's runs.

- <https://code.claude.com/docs/en/agent-sdk/slash-commands.md>: "To run a command, start your
  prompt string with `/<name>`", with `/compact` as an example. A command it does not know is
  sent to the model "as an ordinary message".
- <https://code.claude.com/docs/en/context-window.md>: `/compact` takes instructions, and "The
  summary keeps what you choose".
- <https://code.claude.com/docs/en/prompt-caching.md>: a `-p` run keeps its cache for "One
  hour" on a subscription within the plan's usage, and "Five minutes" with an API key or past
  the limit. "In Claude Code, the cache is effectively scoped to one machine and directory."
  A summary of an expired session "reprocesses that history as uncached input".
- <https://claudeanswers.com/sessions/session-not-found/>, an unofficial reference: from
  version 2.1.223 a session is found by its id from any folder, and transcripts are deleted
  after 30 days by default.

They do not say whether `--disable-slash-commands` bars `/compact`.

## Decided

Each is quoted from SAL-TK-884, approved by the person on 25 December 2026.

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

## Waiting on your answers

Three questions of SAL-TK-884 are open. The parts they settle are marked in the steps.

- **Choice 125**, what counts as paying: SAL-PL-85n.
- **Choice 126**, the session size from which compression is done: SAL-PL-85h.
- **Choice 127**, how the trial is run: SAL-PL-85j and SAL-PL-85m.

## The author's choices

Each may be overruled at approval.

- **Reviewers stay fresh.** A reviewer that remembers its verdict may check only its own
  findings, and a later review is already given its earlier verdicts. The request was for
  implementers.
- **Every author step is covered**, plans' and documents' too. The task says "an author", and
  the mechanism is one. The trial counts implementers only.
- **A session is kept only after an attempt whose work salon committed.** So a discarded
  attempt (a scope violation, a failed run) and an interrupted one are followed by a fresh
  start. Its session would remember work that is gone.
- **A time-out and an answered question keep the session.** Both leave the work committed.
- **A stuck author starts fresh.** This is the main risk: an author that remembers its
  reasoning defends a wrong approach. So an attempt that went on in its session and was sent
  back again is followed by a fresh one, and so is an attempt the person retries after an
  escalation. The trial shows the risk in the share of next reviews passed, the steps that
  reach their loop's limit, and findings given again.
- **An expired session that is large begins fresh**, as a conversation's does. A small one is
  continued and read again at full price. Large here is 40,000 tokens or more, the size the
  Desk and owners use (`RenewFrom`). It is not the compression line of choice 126.
- **A change of effort keeps the session.** A change of model or provider does not.
- **Each attempt still has its own tool endpoint.** It is given on the run's command line, as
  a conversation's turn is, and the tools keep their names.
- **The trial's size and cost.** At least 30 sent-back attempts an arm shows only a large
  difference: a pass rate from 30 is uncertain by some 15 to 18 points each way. On ordinary
  tasks nothing is run twice, so the extra cost is the compression calls and whatever an arm
  costs above fresh. The logs since 16 December hold 234 repeat attempts of implementers, so
  90 should take at least four days. With `salon eval tasks` every run is an extra cost.
- **The working copy of a step keeps its path.** Claude Code's cache is scoped to the folder,
  an older version finds a session only from its folder, and the session remembers paths.
  Salon's file tools take relative paths. Where the folder cannot be made again, the attempt
  gets another and a fresh session.
- **A session outlives a restart of salon.** Its id is in the task's log and its folder is
  derived from the task and the step. Salon removes it when the task is approved, rejected,
  declined or abandoned, and when a step gives it up for a fresh one.
- **A continued author is told only what is new.** A compressed one is also given the standing
  text, role, context files and task again, as these are in its conversation and would be
  summarised.
- **Sessions are off until you turn them on**, by `authorSessions` in `salon.json`: `fresh`
  (as now), `kept`, `compressed`, or what the trial needs.
- **The measure counts cache reads at a tenth** of a fresh token of the same model, changed with
  `--cache-share`. The documents read say only that they cost less. Check the price when you
  run it.
- **Step A2 of `docs/salon/plans/observed_fixes_plan.md` is not taken over.** It asks that an
  interrupted attempt be taken up again. That needs its working copy kept and the attempt not
  rewound, which sending back does not. A2 can build on the session ids this plan records.
- **The trial is not ordered against SAL-PL-60c.** Arms run at the same time, so a change in
  what authors read falls on all three alike, and the measure names each attempt's build.
  SAL-PL-60 shares `Events.cs`, `IAgentProvider.cs`, `MeasureCommand.cs`, `architecture.md`
  and `commands.md`; SAL-PL-79 shares `commands.md`. These are merged as they land.
- **Why this is not what SAL-PL-83 dropped.** It dropped compressing before a wait, as salon
  could not tell which turn a wait follows nor say what the summary keeps. Here the work has
  been sent back, so a turn is certain, and the words are salon's. It dropped a lower
  `compressAt` for the floor of 100,000, which is on `--autocompact`. Whether the floor holds
  for `/compact` is for SAL-PL-85a.

## The second stage

Nothing of it is built by this plan. If the trial pays and you choose it at SAL-PL-85n, a second
plan is written. It would change this:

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
implementer's model in place of `<model>`. It costs some tens of thousands of tokens.

```powershell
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

SAL-PL-85a finds these out, and its findings are written here. SAL-PL-85e and SAL-PL-85h wait
on them.

- Whether the run from the second folder knows the word.
- Whether the `/compact` run prints a `compact_boundary` line with the trigger `manual`. If it
  answers as to an ordinary message or says it is not available, run it again without
  `--disable-slash-commands`.
- Whether the resumed runs report `cache_read_input_tokens`, and whether `cache_creation`
  names one hour or five minutes.
- Where the session's file is, and the version of Claude Code.

## Steps

- [ ] [[a]] {human, spends} **Probe Claude Code's sessions.** The person runs the commands under "The probe" and gives the output to this plan's owner, who writes under "Open" whether a session is continued from another folder, whether `/compact` with instructions works in a headless run with and without `--disable-slash-commands`, how long the cache is kept, and where the session's file is.
- [ ] [[b]] {large} **Record a step's session size.** `UsageReported` in `src/Salon.Core/Events.cs` gains `SessionTokens`, `KeptFor` and `FirstCallFresh`, and `Driver.RunOnProviderAsync` fills them from `AgentUsage`, as `ConversationHost` does for `TurnUsage`. A log written before reads as before, with none of the three. `TaskState` holds, for each step, the last size and when it was reported. A test with the fake provider catches a size that does not reach the log, and one catches an old log that no longer reads. `docs/salon/manual/architecture.md` names the new fields.
  - Files: `src/Salon.Core/Events.cs`, `src/Salon.Core/TaskState.cs`, `src/Salon.Engine/Driver.cs`, `tests/Salon.Engine.Tests/SessionSizeTests.cs`, `docs/salon/manual/architecture.md`
- [ ] [[c]] {after b; large} **Measure repeat attempts.** `salon measure --attempts` reports the attempts of steps whose role is `implementer`, first and repeat apart: their number, median fresh input tokens, tool calls and minutes, median session size where recorded, the share of weighted tokens that repeats took, how many repeats began within an hour of the attempt before, the share of files a first attempt read that an earlier step of its task had read, and cache reads with a figure that adds them at `--cache-share` (0.1) of a fresh token. `--turns` also gives the median size of a compressed session of owners and of Desks at the end of that turn. The counting is in a new `src/Salon.Core/AttemptMeasure.cs`, after `CompressionMeasure`. It reads what logs hold and marks what they do not. Tests on written logs catch a repeat counted as a first attempt, a restarted attempt counted twice and a missing size counted as nothing. "Measuring compression" in `commands.md` gains a section for it.
  - Files: `src/Salon.Cli/MeasureCommand.cs`, `src/Salon.Core/AttemptMeasure.cs`, `src/Salon.Core/TurnMeasure.cs`, `tests/Salon.Core.Tests/AttemptMeasureTests.cs`, `docs/salon/manual/commands.md`
- [ ] [[d]] {after c; gate} **Session sizes are recorded.** The person merges the recording, so that sizes gather from ordinary tasks, and runs `salon measure --attempts` to see that the figures behind the request are given again.
  - Read: account of SAL-PL-85b
  - Read: account of SAL-PL-85c
- [ ] [[e]] {after a; large} **Adapters keep a step's session.** `StepRequest` gains an optional session: its id and whether this run begins it. `ClaudeCommand.Arguments` then passes `--session-id` or `--resume` in place of `--no-session-persistence`, and reports `AgentSessionLost` for a session it no longer has. A provider with `Resume` honours it and offers a way to remove a session by id, at the place SAL-PL-85a found. The fake provider does the same. A provider without `Resume` is given none. Contract tests in `tests/Shared/AdapterContractTests.cs` catch a continued step that begins anew and a lost session not reported; an adapter test catches a removed session's file left behind. `docs/salon/manual/providers.md` says these duties.
  - Files: `src/Salon.Providers.Abstractions/IAgentProvider.cs`, `src/Salon.Providers.ClaudeCode/**`, `src/Salon.Providers.Fake/FakeProvider.cs`, `tests/Shared/AdapterContractTests.cs`, `tests/Salon.Providers.ClaudeCode.Tests/**`, `tests/StubClaude/**`, `docs/salon/manual/providers.md`
- [ ] [[f]] {small} **Words for a continued author.** `PromptBuilder` gains a second method that gives an author going on in its session only what is new, from a template `src/Salon.Core/Texts/continued-attempt.md`: what sent the work back with its failed checks or the person's words, new notes and answers, that it was stopped at its time, the files that differ from what it left (passed in by the caller), files salon put back, a conflict, that the scratch folder is empty and nothing built before is there, and that it must describe its change and report again. It leaves out the standing text, role, context files and task, unless the caller says the session was compressed. Tests catch a send-back reason left out and a compressed author not given its task. The account quotes the template whole.
  - Files: `src/Salon.Core/PromptBuilder.cs`, `src/Salon.Core/Texts/continued-attempt.md`, `tests/Salon.Core.Tests/ContinuedPromptTests.cs`
- [ ] [[g]] {after b, e, f; large} **An author goes on in its session.** With `authorSessions` set to `kept` in `salon.json` (`fresh`, the default, is as now), a new `src/Salon.Core/StepSessions.cs` decides for each author attempt whether to go on or begin fresh, and why, by the rules under "The author's choices". `StepStarted` records the session id, whether it went on, and why not. The driver makes the step's working copy at the same path each attempt, gives `PromptBuilder` the continued words and the files that differ between the commit the last attempt left and the new base, and on a lost session records it and runs the attempt once more, fresh, with the whole prompt. It removes sessions when the task is over. Tests with the fake provider catch an interrupted or discarded attempt's session being continued, a session continued on another model or after a second send-back, and one left after the task ends. A new section "An author that goes on" in `architecture.md` says the rules.
  - Files: `src/Salon.Core/StepSessions.cs`, `src/Salon.Core/Events.cs`, `src/Salon.Core/TaskState.cs`, `src/Salon.Core/SalonConfig.cs`, `src/Salon.Core/SalonJson.cs`, `src/Salon.Engine/Driver.cs`, `tests/Salon.Engine.Tests/KeptSessionTests.cs`, `tests/Salon.Core.Tests/StepSessionsTests.cs`, `docs/salon/manual/architecture.md`
- [ ] [[h]] {after g; large} **Compress a large session first.** With `authorSessions` set to `compressed`, an author that was sent back with a session at or over the line (choice 126) has it compressed before the attempt, with words from a template `src/Salon.Core/Texts/keep-on-compression.md` that ask to keep decisions and their reasons, what was tried and failed, the files that matter and the open findings, and no contents of files. Where SAL-PL-85a found that `/compact` with instructions works, `ISessionCompressor.CompressAsync` takes those words, gives the run's events, and the Claude Code and fake adapters implement it. Where it found that it does not, salon instead asks the old session for a handover note and begins a new session with the whole prompt and the note. Either way the call's tokens are counted on the task, and a compression that fails is recorded and the author goes on uncompressed. Tests catch a small session compressed, a failure that stops the step and a call whose tokens are not counted.
  - Files: `src/Salon.Core/StepSessions.cs`, `src/Salon.Core/Texts/keep-on-compression.md`, `src/Salon.Core/SalonJson.cs`, `src/Salon.Engine/Driver.cs`, `src/Salon.Providers.Abstractions/IAgentProvider.cs`, `src/Salon.Providers.ClaudeCode/**`, `src/Salon.Providers.Fake/FakeProvider.cs`, `tests/Salon.Engine.Tests/CompressedSessionTests.cs`, `tests/Salon.Providers.ClaudeCode.Tests/**`, `tests/StubClaude/**`, `docs/salon/manual/architecture.md`, `docs/salon/manual/providers.md`
- [ ] [[j]] {after c, h; large} **Trial arms, measured apart.** The trial is run as choice 127 settles. Each attempt records the arm it ran in, and `salon measure --attempts` gives for each arm: sent-back attempts, those over the line, cost in weighted tokens with and without cache reads, compression calls, minutes, the share whose next review passed, steps that reached their loop's limit, and findings whose title repeats one of the review before, which undercounts repeats. Tests catch an attempt counted in another arm and a task whose attempts are spread over arms. `commands.md` says the figures.
  - Files: `src/Salon.Core/StepSessions.cs`, `src/Salon.Core/AttemptMeasure.cs`, `src/Salon.Core/SalonJson.cs`, `src/Salon.Cli/MeasureCommand.cs`, `tests/Salon.Core.Tests/AttemptMeasureTests.cs`, `tests/Salon.Core.Tests/StepSessionsTests.cs`, `docs/salon/manual/commands.md`
- [ ] [[k]] {after d, j; gate} **Persistent implementers, built.** The person merges the build and reads what a continued author is told.
  - Read: `docs/salon/manual/architecture.md`, "An author that goes on"
  - Read: account of SAL-PL-85f
  - Read: account of SAL-PL-85g
  - Read: account of SAL-PL-85h
- [ ] [[m]] {after k; human} **Run the trial.** The person turns the trial on, as choice 127 settles, and lets it run until each arm holds at least 30 sent-back implement attempts, and the compressed arm at least 20 at or over the line. They then run `salon measure --attempts` and put its output, with the date, the builds and the version of Claude Code, under a heading "What the trial showed" in a new `docs/salon/manual/session-trial.md`, committed to the main branch.
- [ ] [[n]] {after m; gate} **The trial of kept sessions.** The person reads the figures for the three arms and decides. What counts as paying is as choice 125 settles.
  - Read: `docs/salon/manual/session-trial.md`, "What the trial showed"
- [ ] [[p]] {at n; choice} **How authors run from now.** Which of the three is salon's way on this repository after the trial?
  - a) Kept and compressed | `authorSessions` is `compressed`; a large session costs one summary each time it is sent back | Small: change the setting
  - b) Kept | `authorSessions` is `kept`; no summary is paid and no detail is lost, and sessions grow to `compressAt` | Small: change the setting
  - c) Fresh | As before this plan; the code stays unused until a later plan removes it | Nothing
- [ ] [[q]] {at n; choice} **The second stage.** Is an author carried across the steps of a plan to be planned, as "The second stage" sets out?
  - a) Plan it | The person asks for a second plan; `docs/salon/design.md` would change what it says of each task starting fresh | The planning, until something is built
  - b) Leave it | This plan ends with the first stage | Nothing: it can be asked for later
- [ ] [[r]] {after n, p, q; human} **Set the chosen way.** The person sets `authorSessions` in `docs/salon/salon.json` as chosen, and where the second stage was chosen asks the Desk for its plan.
