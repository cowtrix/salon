# Providers

What an adapter does, and how one is added. The principle is in [design.md](../design.md#providers):
salon may assume of a provider only what its adapter declares.

## What an adapter does

An adapter is a project under `src/Salon.Providers.*`. It implements `IAgentProvider`, and
declares itself in a `ProviderRegistration`, both in `Salon.Providers.Abstractions`.

### The registration

The registration declares:

- its **name**, as `salon.json` and `--provider` give it;
- its **options**, each a flag of the command line with a placeholder for its value. An option is
  an `Executable`, a program that a bare name finds on the path each time, or a `File`, a path
  always made whole. An option may be `Required`;
- its **sign-in advice**: how to install the harness or sign in to it, said to the person when
  the program cannot be started;
- whether a task started with it **needs a description**;
- its **harness folders**, globs of the folders its harness keeps settings in. They are protected
  in every run, whichever provider the run uses;
- the **model-id prefixes** it claims, and whether it **takes any model id**;
- the neutral **efforts** it takes, from `low`, `medium`, `high`, `xhigh` and `max`. The fake
  provider, Claude Code and Codex take all five. Claude
  Code takes `--effort <level>` with the same five names, from `claude --help` of Claude Code
  2.1.357 (23 December 2026): "--effort <level>  Effort level for the current session (low,
  medium, high, xhigh, max)". A level is passed by its own name, straight after `--model`, in a
  step's command and a conversation's alike. No flag is passed where no effort is set.
  Codex takes `-c model_reasoning_effort=<level>` in a step's command, with the same five names
  and no setting where no effort is set. Its list comes from the supported reasoning levels in
  Codex's `models_cache.json`, read on 23 December 2026, which lists them for every model in it;
  the `ultra` and `persistent` that some models also list stay out. The key is not confirmed by
  running Codex until a live run by the person (SAL-PL-73h);
- its **factory**, which makes the provider from the values given for its options.

Salon refuses, before any command runs, a list in which two adapters declare the same option or
an adapter declares a flag salon takes itself, such as `--budget`. The message names the option
and the adapters.

A task is refused at its start where a model id it would use belongs, by prefix, to another
registered provider than the one that runs it, unless the one that runs it takes any id. The
match ignores case. [commands.md](commands.md) gives the message.

An effort that is not on the list of the provider that runs the model is refused in the same
place, before the run: a task or turn at its start, and an eval before its provider is made. A
model with no effort runs at the provider's default and is never refused for effort.

### The duties of a step

To run a step, an adapter:

| Duty | Held by |
|---|---|
| runs the step in the directory given, with no tools but those granted | `Only_the_granted_tools_are_offered_to_the_harness` |
| reports text, tool calls, changed files and usage, each token once | `Usage_is_counted_once` |
| reports the version of its program that a session itself reported, as `AgentProviderVersion` once for each session, and none where its stream gives none (Claude Code gives it; Codex's stream gives none) | `A_recorded_session_reports_the_version_of_the_program_that_ran_it` |
| ends with one `AgentFinished` that tells a verdict from no answer | `A_pass_a_fail_and_an_unreadable_verdict_end_differently` |
| reports a usage limit, and a plain error is not one | `A_usage_limit_is_reported_as_the_limit_and_a_plain_error_is_not` |
| obeys cancellation, and leaves no process | `Cancelling_a_step_ends_the_run_and_leaves_no_process` |
| obeys the timeout, ending as timed out | `A_step_that_outlives_its_timeout_ends_as_timed_out_and_leaves_no_process` |
| writes no secret into its events | `The_tool_token_appears_in_no_event_and_no_result` |
| with `Resume`, begins the session it is given under salon's id, and goes on in it on a later run | `A_continued_step_goes_on_in_the_session_its_first_run_began` |
| with `Resume`, reports a session it no longer holds, and says nothing to the agent | `A_step_that_continues_a_session_not_held_reports_it_lost_and_says_nothing_to_the_agent` |

These tests are in `tests/Shared/AdapterContractTests.cs`. Each adapter's test project links the
file, and runs it against `tests/StubClaude`, which stands in for the harness. The adapter's own
tests hold the rest, such as how its harness's stream is read. The shared tests are among the
slow tests, which start a process.

No shared test holds the directory a step runs in, nor that text, tool calls and changed files are
reported. Each adapter's own tests do.

A step may be given a session (`StepRequest.Session`): its id, a UUID that salon mints anew for
each session it begins, and whether this run begins it. A provider without `Resume` is given none.
A step given none runs keeping no session. Where the provider no longer holds a session it is
asked to continue, it sends `AgentSessionLost` and ends the run as failed with no answer. The
session is honoured on any kind of step: that reviewers begin fresh is the caller's rule. The
Claude Code adapter passes `--session-id` or `--resume` in place of `--no-session-persistence`. A
step runs in a working copy salon made, so none of the person's own sessions are kept there and it
needs no `HomeDirectory`. `KeptFor` is the time each run reports for what it wrote; salon assumes
none.

A provider with `Resume` also implements `ISessionRemover`, which removes a session by its id. It
is no error where nothing of the session is left, and a removal that fails is told to the caller.
The Claude Code adapter removes the file `<id>.jsonl` and the folder `<id>` from every folder
directly in `<user profile>/.claude/projects`, and leaves the folders they were in. It refuses an
id that is not a whole UUID before it touches the disk. `SessionRemovalTests`, its own tests, hold
this.

A provider that can compress a session on request declares
`ProviderCapabilities.CompressesSessions` and implements `ISessionCompressor`.
`CompressAsync(request, words)` must do all of the following:

- Resume the session of `request.Session`, in the folder, model and effort of the request.
- Ask the provider to compress the session and to keep what `words` asks for.
- Report `AgentSessionCompressed` with the trigger `Requested` only where the session was
  compressed, with the size before and, where known, the size after.
- Report `AgentUsage` with the session's `Totals`, also where the compression failed.
- End with `AgentFinished`. That closing event is not the step's.
- Stop at `request.Timeout`, and send `AgentSessionLost` where the session is no longer held.

The Claude Code adapter sends `/compact` and the words as one line on standard input. The run
keeps the flags of the author's run, but leaves out `--disable-slash-commands` and
`--autocompact`, and no other run has slash commands. A `/compact` that is refused ends with exit
code 0 and no error. A compression is therefore done only where the run printed a
`compact_boundary` line with the trigger `manual`. The size after is `post_tokens` of that line.

A step's adapter also reports in `AgentUsage`, where it can say:

- the tokens the session held at its last model call (`SessionTokens`), which is zero where it
  cannot say;
- how long the provider keeps what the step wrote (`KeptFor`) and the fresh tokens of its first
  model call (`FirstCallFresh`), as [for a conversation](#the-duties-of-a-conversation);
- the tokens written to the cache to be kept five minutes (`FiveMinuteWriteTokens`) and an hour
  (`HourWriteTokens`). They are part of `InputTokens` and cover the same calls, a subagent's
  among them, as they price what was spent;
- the tokens of the whole session since it began (`Totals`): input, cache written, cache read and
  output, each summed over every model. The Claude Code adapter takes them from `modelUsage`.

Null means the adapter cannot say, and zero that the provider said zero. The Claude Code adapter
takes the two write counts from `cache_creation`. Where a run wrote to its cache and gave no
`cache_creation`, both are null. The Codex adapter reports none of these.

### The duties of a conversation

A provider that holds conversations also implements `IConversationProvider`, declares
`ProviderCapabilities.Resume` and runs one turn at a time. It:

- keeps the session under salon's session id, the UUID in `TurnRequest.SessionId`. A first turn
  begins the session. A later one continues it;
- reports a lost session with `AgentSessionLost` when it no longer holds the one asked for, and
  says nothing to the agent. The turn then ends as failed, and salon gives it again to a new
  session once, begun again from the conversation's log. A turn that takes a request for a
  hand-over is the exception: no new session is asked for a note, and only what was said and is
  unanswered is given again;
- verifies that the conversation is isolated before it offers `Resume`. Where a harness keeps
  sessions by the directory it runs in, it runs in `TurnRequest.HomeDirectory`, so that the
  person's own sessions in the working directory cannot continue the conversation unseen;
- reports in `AgentUsage`, where it can say, how long it keeps what the turn wrote (`KeptFor`,
  the shortest where there are several times) and the fresh tokens of the turn's first model call
  (`FirstCallFresh`). Both are of the session's own calls, not a subagent's. Salon gives up a
  large session of the Desk or of a plan's owner for a new one when it was last used longer ago
  than `KeptFor`, except before a turn that takes a request for a hand-over, which resumes it.
  With no `KeptFor`, the session is always continued; with no `FirstCallFresh`,
  `salon measure --turns` prints it as unknown. The Claude Code adapter takes both from the usage
  of the model calls in its stream. The Codex adapter reports neither.

No shared test holds these duties of a conversation yet. The shared tests hold a step's session,
but nothing shared checks that an adapter keeps a conversation's session under salon's session id
between turns, reports `AgentSessionLost` for a turn, or verifies isolation before it offers
`Resume`.

A role that moves to another provider begins a new session there, as after a lost session. The
old session is never given to the new provider ([workflows.md](workflows.md#which-model-runs-a-step)).

### The steps to add an adapter

1. Make the project under `src/Salon.Providers.*`, with its registration.
2. Make its test project under `tests/`, which links `tests/Shared/AdapterContractTests.cs` and
   runs against `tests/StubClaude`.
3. Add its registration to the list in `src/Salon.Cli/ProviderRegistrations.cs`.
4. Add one `ProjectReference` to `src/Salon.Cli/Salon.Cli.csproj`.
5. Add the project, and its tests, to `Salon.slnx`.
6. Add the adapter's product name to `ProductNames` in
   `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs`, so that the scan looks for it. No
   assembly gives the name, so the scan cannot find it alone.

Nothing else changes: not Core, the engine, the page, nor the command line's lists of flags.
`ConversationArchitectureTests` refuses any file of `src` that names the provider outside its
adapter, `ProviderRegistrations.cs` and the `ProjectReference` lines of `Salon.Cli.csproj`. It
looks for the name and its options as quoted or flag text, the adapter's assembly and types,
its harness folders, its claimed prefixes and its product's name. The fake provider may be named by
the page's made-up worlds and the tests, but not by Core, the engine or another adapter's
project. It also refuses `Salon.Core` and `Salon.Engine` any reference to a provider's project
but the abstractions.

### No conversations

Where a repository's provider holds no conversation, it has no Desk, plan owner or Specialist: a
turn is refused, and the refusal names the registered providers that hold them. An approved plan
goes on without its owner. A ready step starts with its approved line, and the gate shows what the
plan's lines name. SAL-CN-12 says how the plan goes on where its owner gives no turn.

### No provider named

A repository with no `provider` in `salon.json` is refused where it needs one, with advice to add
`"provider": "<name>"` and the registered names. [commands.md](commands.md) says which commands
are refused and which carry a provider of their own.
