# The session trial

The trial compares three ways for an author to run again, on the repository's ordinary tasks. Its
figures decide whether persistent implementers pay (plan `SAL-PL-85`).

## The arms

| Arm | An author that runs again |
|---|---|
| `fresh` | begins with no memory of its earlier attempts |
| `kept` | goes on in its session, by the rules under [An author that goes on](architecture.md#an-author-that-goes-on) |
| `compressed` | as `kept`, and where it was sent back with a session of 150,000 tokens or more, that session is compressed first |

Set `authorSessions` to `trial` in `docs/salon/salon.json`. Salon then draws each task's arm from
the task's id, a third to each, and records it at the start of each author attempt. No task is run
twice. Two tasks in three run the new behaviour meanwhile.

## How the arms are measured

`salon measure --attempts` gives the figures of each arm, of implementer steps only.
[The trial arms](commands.md#the-trial-arms) says what each figure counts. An attempt is counted
in its task's arm even where it began fresh, so that an arm shows what choosing its value would
give.

The trial runs until each arm holds at least 30 sent-back implement attempts, and the
`compressed` arm at least 20 at or over the line. The output then goes under the last heading of
this page, with the date, the builds and the version of Claude Code.

Against the `fresh` arm, persistent implementers pay where all of these hold:

- sent-back attempts take clearly less time: a median at least a fifth lower, compression included
- their cost, with cache reads counted, rises by no more than a tenth
- the next review passes no less often

The person reads every figure and decides.

- An author that remembers its reasoning may defend a wrong approach. The share of next reviews
  passed, the steps that reached their loop's limit and the findings given again show it.
- 30 attempts an arm show only a large difference. A pass rate from 30 is uncertain by some 15 to
  18 points each way.
- The arms run at the same time, so a change in what authors read falls on all three. The builds of
  each arm's attempts are named.

## What the trial showed
