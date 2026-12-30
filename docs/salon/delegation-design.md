# Delegating work without losing control

Design note, 30 December 2026. This draws on public discussions of coding
agents and on Salon's own task records. The proposals below are questions
to test. The [roadmap](roadmap.md) records which work we have chosen.

## What happens when I come back?

I leave two agents working on a change. When I come back, one has finished.
The other has found an ambiguity in the plan. The tests passed before the
last edit. I have ten minutes before a meeting.

Can I tell which decision is mine, what my answer would change and whether
the work is safe to merge? How much of two conversations must I read first?

This is the test I would put to Salon. **A person should be able to delegate
more work without having to keep more of the project in their head.**
The same test applies to one task picked up again a week later.

## What developers describe

We looked at Hacker News launch discussions and replies, accounts from
Claude Code and Codex users, and issues filed against development tools.
These are self-selected accounts. Several writers build tools of their own.
An issue shows where someone got stuck at the time. It may since have been
fixed. The discussions suggest problems worth testing, but cannot tell us
how common they are or whether Salon solves them.

### A notification still leaves the reader with work

In the [Conductor discussion](https://news.ycombinator.com/item?id=44594584),
some developers use a second task to fill the time while a build runs.
Others already struggle to review the output of one agent. In the
[Agent-Manager discussion](https://news.ycombinator.com/item?id=49107749),
people who wanted to see which terminal needed input also described the
effort of getting back into the task once they found it.

The [Desk design](desk-design.md#what-deserves-attention) proposes showing
each decision once, who can make it and what it holds up. Try it with four
tasks waiting on one answer. Can the person see all four consequences from
the question? Can they leave it unanswered and find the work that can still
go ahead? Grouping the four tasks should never hide a second decision.

### The first disagreement often appears in the diff

The [author of QualityLayer](https://www.reddit.com/r/ClaudeCode/comments/1xu7nwj/getting_my_teammates_to_review_claude_codes_plan/)
describes teammates learning the intended approach only when the pull
request arrived. They moved discussion of the plan ahead of implementation.
At the other extreme, a [Codex user](https://www.reddit.com/r/codex/comments/1sc7g2x/how_are_you_actually_running_codex_at_scale/)
questions whether writing up a small bug as an issue takes longer than
explaining it directly to an agent.

Ask early when the answer changes what counts as correct. In our export
demo, should a retry include an invoice corrected after the export began?
The answer changes which records to read and how to test the result. Keep
that decision in the plan so a fresh agent can use it. A small change with
a clear expected result should still be easy to give directly to a task.

### People already arrange blind reviews by hand

One [Claude Code user](https://www.reddit.com/r/ClaudeCode/comments/1yujeiy/when_codex_reviews_claude_codes_work_how_much/)
describes passing a diff to a fresh Codex session and taking findings back
to the author. The hard part is choosing what to pass along. The reviewer
needs the agreed requirements. Seeing the author's argument first risks
repeating the same assumption. A reply describes keeping the actual test
summary with the revision tested, after a command succeeded with tests skipped.

There is a cost to another pair of eyes. In a [discussion of repeated
reviews](https://www.reddit.com/r/ClaudeAI/comments/1x4ssct/does_claude_code_find_new_bugs_every_time_you_ask/),
each pass found more supposed bugs. The author could no longer tell when
to stop.

Salon already limits retries. To judge whether a retry was worthwhile,
keep the requirement, the failing case and the evidence for the repair
together. Separate a defect from a preference or an uncertainty. At a
gate, distinguish a fresh check from a result carried forward, and explain
why an earlier result still applies.

We have one useful case. In [SAL-TK-1098](tasks/20261228-2041-reviewed/summary.md)
the checks passed three times. The reviewer twice found ways the page
could misrepresent paused work. The [account of the landing](../../CONTRIBUTING.md#how-we-use-salon)
also records what remained uncertain. Counting two findings alone would
tell us little about the quality of review across the project.

### Separate working copies still share a machine

A [developer running several Codex sessions](https://www.reddit.com/r/codex/comments/1sc7g2x/how_are_you_actually_running_codex_at_scale/)
had to remember which branch contained a fix and where each change should
land. [Vibe Kanban users](https://github.com/BloopAI/vibe-kanban/issues/2472)
wanted to reuse existing worktrees because of setup time and untracked
project files. A [Claude Code report](https://github.com/anthropics/claude-code/issues/59341)
describes hooks failing because a new worktree lacked dependencies.
Other [parallel sessions](https://www.reddit.com/r/ClaudeCode/comments/1xyvf8b/struggling_with_managing_multiple_claude_code/)
interfered through scratch files and browser tabs.

Show the base, destination and dependencies of a change. After a restart,
check where the agent is actually working before reporting a successful
handover. A [Codex handoff report](https://github.com/openai/codex/issues/34238)
illustrates the cost of getting that wrong.

Try two tasks that need the same database and port. Where the project can
provide separate resources, give each task its own and release them when
it ends. Otherwise queue the tasks and say why. Never assume it is safe
to copy credentials into a new working directory to make a build pass.

### Permission to proceed needs a clear boundary

Some [Claude Code users](https://www.reddit.com/r/ClaudeCode/comments/1wwho5x/how_do_you_guys_tackle_permission_wars_with_cc/)
want to bypass repeated permission prompts. Others describe [isolating the
environment](https://www.reddit.com/r/ClaudeCode/comments/1xyvf8b/struggling_with_managing_multiple_claude_code/)
so routine commands can run without exposing credentials. One developer
[simplifying their setup](https://www.reddit.com/r/ClaudeCode/comments/1yw3zol/is_your_claude_code_setup_getting_simpler_over_time/)
moved frequently overlooked instructions from prose into scripts that fail.

Before approval, distinguish what Salon can refuse to commit from what a
command can do to the machine. Today's file checks cannot contain a build.
The [CI proposal](ci-design.md) and [distributed contribution design](distributed-contribution-design.md)
need a stronger boundary before running unfamiliar code. A contributor's
passing report carries no authority to cross it.

## Why someone might stay with the CLI

The strongest comparison is a developer who already knows their tools.
They have a terminal, scripts they trust, a way to resume work and perhaps
a second session for review. What would they be willing to replace?

| Objection | What Salon would have to demonstrate |
|---|---|
| [My CLI will do this soon.](https://news.ycombinator.com/item?id=47140322) | Change providers and keep the project's checks, decisions and approval rules. Show where the providers' abilities still differ. |
| [I already spend too much time on setup.](https://www.reddit.com/r/ClaudeCode/comments/1yw3zol/is_your_claude_code_setup_getting_simpler_over_time/) | Let a newcomer try one reviewed change and discard it. Show every file and commit they would keep on adoption. |
| [The agents spend too much talking to each other.](https://www.reddit.com/r/ClaudeCode/comments/1spgb3y) | Account separately for planning, implementation, review, repairs and coordination. Compare the total with a simpler workflow on the same task. |
| [I cannot review changes any faster.](https://news.ycombinator.com/item?id=46993479) | Measure the time and decisions needed to accept a correct change, including work sent back and defects found later. |

The [first task today](manual/getting-started.md) requires configuration.
Allocating an address can commit a catalogue change before the person has
accepted any code ([SAL-CN-1](concepts/SAL-CN-1-address.md)). That is a
substantial commitment for someone still deciding whether to use Salon.
The [isolated trial](onboarding-design.md) would let them defer it. We
should also find out which records teams want in their source history.

## What to test first

Start with developers who already hand work between sessions. They can
show us what Salon saves and which familiar controls they miss. Include
people who prefer one agent. If they only want a notification when a
command finishes, a terminal may already serve them well.

1. **First use.** Watch a newcomer attempt a small change in a familiar
   repository. Record setup time, help needed and unexpected writes.
   Ask them to discard the trial and check the original checkout.
2. **Returning to work.** Interrupt a change after a decision and before
   verification. On return, ask which decision still stands, what is
   waiting and which revision passed. Record wrong answers as well as
   time spent finding the evidence.
3. **Review.** Include changes with known defects and correct changes.
   Have an independent person assess findings without knowing which
   workflow produced them. Count missed defects, justified repairs and
   unnecessary returns. Report how many changes were examined.
4. **Parallel work.** Compare independent changes with two changes that
   share a dependency. Include setup, integration, conflict repair and
   human review in elapsed time. Record active human time separately.

Compare Salon with the developer's usual CLI and scripts. Use matched
tasks, the same starting revision, models, spending ceiling and acceptance
checks. Alternate which workflow goes first. Include failed and abandoned
runs. Report actual spend and any overrun. [SAL-CN-4](concepts/SAL-CN-4-limit.md)
explains weighted tokens and when Salon checks its limit.

Use the [evals](manual/evals.md) for controlled cases and
[`salon measure`](manual/commands.md) for what the local logs can establish.
A gate left open overnight tells us how long work waited. It cannot tell
us how long the person spent thinking. Ask the person or observe the trial.

If a second agent saves ten minutes of waiting and adds fifteen minutes
of review, show both figures. If a direct task does as well as a plan,
keep the direct route easy to find.
