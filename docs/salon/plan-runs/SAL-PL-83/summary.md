---
plan: SAL-PL-83
outcome: landed
approved: 2026-12-24T23:17:31Z
ended: 2026-12-25T03:36:08Z
branch: sal/pl-83
into: main
base: 0d292f34b6e711ad9055e9761d0317b98898a344
tokens: 3632016
budget: 3858121
---

# Plan SAL-PL-83

Landed: its last gate, f, landed in main. At that landing these waited on the person to be marked done: SAL-PL-83g.

## Steps

- **a** **Measure the cost of conversation turns.** `src/Salon.Core/TurnMeasure.cs` defines `TurnMeasure`, a pure count over the events of conversations. `salon measure --turns [--since <date>] [--until <date>]` in `src/Salon.Cli/MeasureCommand.cs` reads the conversation logs of this repository's Desk, plan owners and Specialists from the data folder, writes nothing and takes no provider. Fresh tokens are input less cached. A turn began a session where its `TurnStarted` is marked `Fresh`, whatever ended the session before. A turn is after a break where it began over an hour after the last turn of the same session ended, and its fresh tokens came to 80% or more of the session's size before it. The command prints, for owners, the Desk and Specialists apart, and for each plan's owner: turns, fresh and weighted tokens, turns after a break, fresh in them and the old session read again. For each provider it prints turns by length of break (under 5 minutes, 5 to 15, 15 to 60, over 60), with the number of each whose fresh tokens reached 80% of the earlier session. It splits all other fresh tokens into turns that began a session, turns that compressed, and the rest by cause and by length of break, with their output tokens and tool calls. It prints the median fresh tokens of a turn that began a session beside that of a turn after a break, the difference times the turns after a break as an estimate of the saving, and the turns after a break whose lines told only of a merge, an expected cost passed or an unchanged check. Tests in `tests/Salon.Core.Tests/TurnMeasureTests.cs`, with made-up events, catch a turn of a new session counted as after a break, an old session counted as more than the turn's fresh tokens, and a turn with no recorded usage counted as free. A test copied from `tests/Salon.Engine.Tests/MeasureCommandTests.cs` catches a command that writes a file or leaves out an owner. `docs/salon/manual/commands.md` gets the heading "Measuring turns" with these definitions. SAL-TK-717 and SAL-TK-719, which built the compression measure, used 215,719 and 238,551 weighted tokens, so expect about 450,000.
  Size: large. SAL-TK-857 (870,034 weighted tokens): merged.
- **b** **Record the turn figures.** Build the plan's branch, run `salon measure --turns` on this machine, and commit the output to `docs/salon/manual/turn-cost-baseline.md` on the plan's branch, under the heading "Before any change", with the command, the date and the build. The command and its estimate of the saving spend no tokens.
  Done, and by no task of the plan.
- **c** **The turn measure and its figures.** The person compares the figures with the table of 2026-12-25 and sees whether a new session costs enough less than an old one to build SAL-PL-83d and SAL-PL-83e.
  Landed 2026-12-25T01:10:09Z.
- **d** **Keep what was said and decided.** `ConversationState.Message` in `src/Salon.Core/Conversation.cs` gives a new session a part headed "What the person said and decided", before "What was said before". The part holds what the recap of 12,000 characters does not reach, of three kinds. The first kind is each proposal and fork, with the number, whether the proposal or fork still waits, what the person decided and the person's reason. A proposal that the person approved, and whose task the person then declined, says in the part that the task was declined, from the standing that salon reported (`ConversationState.Reported`). The second kind is each line of salon's that tells of a decision of the person, with the agent's first answer to the line. The lines of the second kind are those that `ConversationState.Told` holds under the keys `change:`, `answered:`, `landed:`, `rejected:`, `branch:revise:` and `branch:sent-back:` of `Owner.Events`, and under the key `news:<plan>:declined` of `Escalations.DeskNews`. The line under `landed:` carries the person's answers to the choices of a gate. The third kind is each thing the person said, with the agent's first answer. The part holds at most 16,000 characters, cuts a line of salon's at 2,000 characters and any other entry at 1,000, and says how many entries were left out. Where not all fits, the part keeps waiting proposals and forks first, then the person's decisions, then the person's words, each newest first. Each quoted line is set in, as the recap's lines are. The content of another checkout stays withheld, as `ToldTo` withholds the content now. A Specialist's new session is not given the part: `ConversationSettings` in `src/Salon.Engine/ConversationHost.cs` gains whether a new session is told the part, which `OwnerRoom` and `DeskRoom` set and `SpecialistRoom` does not, and `ConversationHost.TurnAsync` passes the choice to `Message`. The step updates `docs/salon/concepts/SAL-CN-12-plan-owner.md`, "Its turns", and `docs/salon/manual/server.md`, "The Desk", to say what the part holds. Tests in `tests/Salon.Core.Tests/KeptTests.cs` catch a decision of the person missing after a long talk, a gate's answer missing after a long talk, a declined task that the Desk could take for one that stands, a waiting proposal that the new session cannot withdraw, another checkout's words given, and a line that could pass for salon's own mark. Tests in `tests/Salon.Engine.Tests/KeptSessionTests.cs`, copied from `tests/Salon.Engine.Tests/ConversationHostChecksTests.cs`, catch an owner or a Desk whose new session lacks the part, and a Specialist whose new session is given the part.
  Size: unmarked. SAL-TK-863 (608,402 weighted tokens): merged.
- **e** **New session after a long break.** `AgentUsage` in `src/Salon.Providers.Abstractions/IAgentProvider.cs` gains how long the provider keeps what the turn wrote, and the fresh tokens of the turn's first model call, each empty where the provider cannot say. The Claude Code adapter reads both from its stream, and takes the shortest time that anything was written for. The fake provider can give both. Other adapters give nothing. `TurnUsage` records both. `ConversationSettings` gains the size from which a session is renewed, which `OwnerRoom` and `DeskRoom` set and a Specialist does not. `ConversationHost.TurnAsync` begins a new session where the last turn ended longer ago than the recorded time and the session holds at least that size, and records `SessionLost` marked as given up for age. Where no time was recorded, the session is continued. Each role's size is the median fresh tokens of a turn that began a session in `docs/salon/manual/turn-cost-baseline.md`, and no less than 40,000. Where that median is not below the median turn after a break, the role gets no size, and the step's account says so. `src/Salon.Core/Texts/owner.md` and `desk.md` say that salon may begin a new session after a long break, what the new session is told, and that a promise or a refusal is to be said in an answer. `salon measure --turns` prints the sessions given up for age, and the first call's fresh tokens beside the earlier session's size where recorded. `docs/salon/concepts/SAL-CN-12-plan-owner.md`, "Its turns", `docs/salon/manual/server.md`, "The Desk", `docs/salon/manual/providers.md`, "The duties of a conversation", and `docs/salon/manual/commands.md`, "Measuring turns", say the same. The table under "The manual" in `docs/salon/README.md` gets a row for `manual/turn-cost-baseline.md`. Tests in `tests/Salon.Engine.Tests/RenewedSessionTests.cs`, copied from `tests/Salon.Engine.Tests/ConversationHostChecksTests.cs`, catch a session renewed within the kept time, a small session renewed, a Specialist's session renewed, a new session that lacks the unanswered words, and a session renewed where the provider gave no time. A test of the Claude Code adapter catches five minutes read as an hour.
  Size: large. SAL-TK-867 (669,011 weighted tokens): merged.
- **h** **Keep the person's answers from being cut.** In the part "What the person said and decided", built in `src/Salon.Core/Conversation.cs`, a line of salon's that tells of a decision of the person is cut at 2,000 characters whatever the length of the agent's first answer, and that answer is cut at 1,000 characters of its own. The entry of an answered fork gives the letter of the option taken, then the person's words, and only then the option's label and the question, so that a long label does not push out the person's words. The other limits of the part stay, its 16,000 characters among them. `docs/salon/concepts/SAL-CN-12-plan-owner.md`, "Its turns", and `docs/salon/manual/server.md`, "The Desk", say the limits as they then are. Tests in `tests/Salon.Core.Tests/KeptTests.cs` catch a gate's answers cut below 2,000 characters by a long answer of the agent, the person's words lost behind a long label, and an entry that does not say whether a proposal waits, was approved or was declined. A test in `tests/Salon.Engine.Tests/KeptSessionTests.cs`, with the Desk's own settings, catches a new session that is told a proposal with a checkout and is not marked as quoting that checkout.
  Size: unmarked. SAL-TK-872 (197,648 weighted tokens): merged.
- **f** **New sessions after long breaks land.** A plan's owner and the Desk are given a new session, with what was said and decided, where the provider no longer keeps the old one.
  Landed 2026-12-25T03:36:08Z.
- **g** **Measure turn cost a week after landing.** A week after SAL-PL-83f lands, run `salon measure --turns --since <the day of the landing>` and add the output to `docs/salon/manual/turn-cost-baseline.md` under the heading "A week after". Compare the fresh and weighted tokens of turns after a break with the figures of SAL-PL-83b, and say whether an owner or the Desk had to be told again of something decided.
  Not done.

## Mends

- SAL-TK-871: merged.

## Landings

- 2026-12-25T01:06:41Z gate c: checks at d3a893a81c5d. Carried, not run there: 'build' passed at d3a893a81c5d (0 paths changed since); 'test' passed at d3a893a81c5d (0 paths changed since).
- 2026-12-25T01:10:00Z gate c: approved by cowtrix.
- 2026-12-25T01:10:09Z gate c: landed.
- 2026-12-25T03:26:36Z gate f: approved by cowtrix.
- 2026-12-25T03:35:29Z gate f: checks at 60cc44e85236. Carried, not run there: 'build' passed at 60cc44e85236 (0 paths changed since); 'test' passed at 60cc44e85236 (0 paths changed since).
- 2026-12-25T03:36:08Z gate f: landed.

## Carried after a task's merge

- 2026-12-25T00:52:13Z checks of task 20261225-1021-reviewed's merge at b27e049c63b5. Carried, not run there: 'build' passed at 1285346e27ae in task 20261225-1021-reviewed's check step (2 paths changed since).
- 2026-12-25T01:55:32Z checks of task 20261225-1213-reviewed's merge at d3854112b0fd. No check was run there. Carried: 'build' passed at 26819dd02b7b in task 20261225-1213-reviewed's check step (2 paths changed since); 'test' passed at 26819dd02b7b in task 20261225-1213-reviewed's check step (2 paths changed since).
- 2026-12-25T02:48:56Z checks of task 20261225-1303-reviewed's merge at 5cf9e4ba79f1. No check was run there. Carried: 'build' passed at e5c9cfcde8db in task 20261225-1303-reviewed's check step (3 paths changed since); 'test' passed at e5c9cfcde8db in task 20261225-1303-reviewed's check step (3 paths changed since).
- 2026-12-25T03:08:32Z checks of task 20261225-1359-reviewed's merge at c6527d1c650f. No check was run there. Carried: 'build' passed at 1a403d1971f1 in task 20261225-1359-reviewed's check step (2 paths changed since); 'test' passed at 1a403d1971f1 in task 20261225-1359-reviewed's check step (2 paths changed since).

## Changes

- 2026-12-25T01:57:22Z change 1 proposed: A new session can lose part of your answers at a gate, or your words on a fork, behind a long reply or a long option label; one small step before the landing fixes both.
  - Added: - [ ] [[h]] {after e} **Keep the person's answers from being cut.** In the part "What the person said and decided", built in `src/Salon.Core/Conversation.cs`, a line of salon's that tells of a decision of the person is cut at 2,000 characters whatever the length of the agent's first answer, and that answer is cut at 1,000 characters of its own. The entry of an answered fork gives the letter of the option taken, then the person's words, and only then the option's label and the question, so that a long label does not push out the person's words. The other limits of the part stay, its 16,000 characters among them. `docs/salon/concepts/SAL-CN-12-plan-owner.md`, "Its turns", and `docs/salon/manual/server.md`, "The Desk", say the limits as they then are. Tests in `tests/Salon.Core.Tests/KeptTests.cs` catch a gate's answers cut below 2,000 characters by a long answer of the agent, the person's words lost behind a long label, and an entry that does not say whether a proposal waits, was approved or was declined. A test in `tests/Salon.Engine.Tests/KeptSessionTests.cs`, with the Desk's own settings, catches a new session that is told a proposal with a checkout and is not marked as quoting that checkout. - Files: `src/Salon.Core/Conversation.cs`, `tests/Salon.Core.Tests/KeptTests.cs`, `tests/Salon.Engine.Tests/KeptSessionTests.cs`, `docs/salon/concepts/SAL-CN-12-plan-owner.md`, `docs/salon/manual/server.md` - Same file: `SAL-PL-78c`, `SAL-PL-78d`, `SAL-PL-78e`, `SAL-PL-78h`, `SAL-PL-78j`, `SAL-PL-79b`, `SAL-PL-79c`, `SAL-PL-79d`, `SAL-PL-79h`, `SAL-PL-79j`, `SAL-PL-79m` and `SAL-PL-80a` write under other headings or lines of `docs/salon/manual/server.md`.
  - Changed f, which was: - [ ] [[f]] {after e; gate} **New sessions after long breaks land.** A plan's owner and the Desk are given a new session, with what was said and decided, where the provider no longer keeps the old one. - Read: `docs/salon/concepts/SAL-CN-12-plan-owner.md`, "Its turns" - Read: added lines holding `What the person said and decided` - Read: account of SAL-PL-83e
  - and would be: - [ ] [[f]] {after h; gate} **New sessions after long breaks land.** A plan's owner and the Desk are given a new session, with what was said and decided, where the provider no longer keeps the old one. - Read: `docs/salon/concepts/SAL-CN-12-plan-owner.md`, "Its turns" - Read: added lines holding `What the person said and decided` - Read: account of SAL-PL-83e - Read: account of SAL-PL-83h
- 2026-12-25T02:08:28Z change 1: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

3,632,016 of 3,858,121 weighted tokens used: 2,432,422 by its tasks, 1,199,594 by its owner's turns.
- Approved with 2,258,121 weighted tokens by cowtrix.
- 900,000 weighted tokens added by cowtrix.
- 700,000 weighted tokens added by cowtrix.

## Friction

- The budget was added to.
- The budget was added to.
- main conflicted with the plan's branch in docs/salon/manual/server.md.

By task, as each task's log shows it:

- SAL-TK-857: refused 4, waited 1, review finding 1, said 1.
- SAL-TK-863: refused 2, waited 1, review finding 1, said 1.
- SAL-TK-867: refused 3, waited 1, review finding 1.
- SAL-TK-871: review finding 1.
- SAL-TK-872: review finding 1.

Said by agents, in their own words:

- SAL-TK-857 implement attempt 1:
  > build and test calls waited in the machine's queue: one build waited 5+ minutes and one test run 10+ minutes before starting, each needing repeated calls, for runs that took under 30 seconds. That was a large share of a 30-minute step. Letting a queued call block until it runs, or a lane for short selected runs, would have spared it.
- SAL-TK-863 implement attempt 1:
  > One test call waited 5 minutes in the queue for the machine's memory and processors before it could start, of this step's 30 minutes. A shorter wait, or time in the queue not counted against the step, would have spared it.
