---
task: 20261125-1200-design-frictions
date: 2026-11-25
drafted: later, from docs/salon/design.md; the time of the day is not known
---

# Frictions of 2026-11-25: questions to the person, and a stop by a slip

## Friction

- **Open questions arrive as a block, and are answered as threads.** Noted by the person on
  2026-11-25, while reviewing the plan for the Claude Code adapter. Summaries of that work:
  `docs/salon/tasks/20261125-1000-adapter-plan-cold-read/summary.md` and
  `docs/salon/tasks/20261125-1400-claude-code-adapter/summary.md`.

  What happened: the agent finished a plan and ended with one message holding several unrelated
  questions, each with its own background. The person answered some, in passing, inside a later
  message about something else. The agent then had to work out which were settled, and one
  status line overstated an agreement. Answers ended up spread over chat, the plan and the
  design document, and the working rule became "take them one at a time", which is a thread per
  question done by hand.

  Proposal, what this suggests for salon:
  - **A question is a thing, not a paragraph.** Each one an agent needs answered is raised
    separately, with its own state: open, answered, withdrawn. In the proposed shortcode
    addresses (`SAL-CN-1`) a question is its own kind, `QN`, and raising one goes through the
    Catalogue, the proposed single register of addressable things, which alone gives addresses.
  - **Each question has its own thread.** Background, the agent's recommendation, the person's
    reply and any follow-up stay together. The page shows open questions as a list of threads,
    not as the tail of an agent's last message.
  - **An answer is recorded where the question lives,** and the plan or design text that
    depended on it cites the question. Nobody has to infer agreement from a general "go ahead".
  - **Each question says what it blocks.** The person can then see that one answer frees four
    plan steps and another frees none, and the driver can carry on with whatever is not blocked.
  - **A gate is a question with teeth.** The gate of a workflow and a question raised mid-plan
    are the same kind of exchange and could share one mechanism.

  Built and not built: on the page this is the `ask` widget: a thread in the conversation with
  its own state, replies and "blocks" line. Registering it as a `QN`, and the driver carrying
  on with what is not blocked, are not built.

  Until salon has this, while the process is run by hand: questions go in the plan under "Open
  questions", numbered, each with what it blocks; they are discussed one per message; and each
  answer is written back under its question with the date before moving on.

- **A juncture is not an open question.** Noted by the person on 2026-11-25, at the last of
  five questions put to them.

  What happened: two different exchanges had been filed under one heading.
  - **An open question.** The agent lacks something only the person has: an intent, a
    requirement, a preference. The set of answers is open. The agent may sketch a proposal to
    make the question concrete, but it does not know the answer space.
  - **A juncture.** The work has reached a fork. The agent has worked out a small, closed set
    of options and what follows from each, and it may think one of them is worth elevating. The
    person can settle it in a word.

  The evidence that these differ: questions 1 to 4 were each put with a recommendation, and
  every one was answered with something outside the options offered (judge by task, not path;
  store the outcome for tasks run in the main tree too; tools served by salon, not a shell;
  approved scripts and a probe directory). They were open questions dressed as junctures, and
  the options narrowed the discussion before it had started. Question 5 was a real juncture,
  and "go with your recommendation" settled it.

  Proposal, what salon should make explicit:
  - **The two are different types** with different forms. A juncture would get its own kind of
    shortcode address beside `QN`, the kind for a question. On the page they are two widgets in
    a conversation: `ask` (a thread) and `choose` (options).
  - **A juncture states:** the fork; the options, as a closed list; what each one leads to and
    what it costs to reverse; which option the agent elevates, if any, and why; and what
    happens if nobody answers.
  - **Elevating an option is a deliberate act, not a habit.** "I recommend B" is a claim that
    the agent has enough of the picture to choose. When it has not, the honest form is an open
    question with no options attached. A juncture with no elevated option is also valid: the
    options are clear and the agent has no grounds to prefer one.
  - **The agent declares any stake in the choice.** Question 5 was whether to accept a test the
    author had written as meeting a step the author was judged by. The recommendation came
    from an interested party, and the juncture should say so on its face.
  - **A juncture says whether work can proceed on the elevated option.** If the choice is cheap
    to reverse, the agent takes the elevated option, records that it did, and the person can
    overturn it later. If it is costly to reverse, or the agent has a stake, it waits. An open
    question has no default to proceed on, so it always blocks whatever depends on it.
  - **An answer outside the options turns a juncture back into an open question.** That is
    worth recording when it happens, because it means the agent misjudged how much it knew.

  While the process is run by hand: say which of the two is being asked. Give options and a
  recommendation only for a juncture; put an open question plainly, with background and no menu.

- **Running work was stopped by a slip.** 2026-11-25. Summary of the work:
  `docs/salon/tasks/20261125-1410-agent-tools/summary.md`, which tells of a verifier stopped by
  accident.

  What happened: while looking through the harness's view of its agents, the person stopped a
  verifier that was fifteen minutes into a check, without meaning to. The control acted at
  once. The work could be resumed, which was luck in the harness, not design.

  Proposal, what salon takes from it:
  - **Stopping running work asks first.** Any control that stops a step, an agent or a task
    names what will be stopped and how long it has been running, and waits for a second action.
    This holds on the page and on the command line.
  - **Looking is never stopping.** Views that show running work carry no control that ends it
    on a single action.
  - **A stop is recorded** as an event with who asked, so a task that ended early says why.
  - **A stopped step can be taken up again** where the provider allows it, and the summary says
    whether it was.

  Where it stood when the design document was written: the page could start tasks and decide
  gates. Declining at a gate ends a task and asks first; nothing on the page could stop work
  that was under way. This proposal applies from the first control that can.
