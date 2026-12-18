---
task: 20261218-1200-design-frictions
date: 2026-12-18
drafted: later, from docs/salon/design.md; the time of the day is not known
---

# Frictions of 2026-12-18: Nova's Specialist, a search warning, and questions nobody could see

Nova is another repository that salon runs tasks in. Migration is a Specialist there: a
long-running agent under the Desk, with a goal of its own, that dispatches tasks.

## Friction

- **A search warned of files it would never have shown.** 2026-12-18, Nova, NOV-TK-14.

  What happened: the write step checked that no ship, captain or report is built by searching
  `core/` and `Resources/`, then reported the absence as unverified: "The search tool reported
  that some files were too large or could not be read." Every `list_files` and `search_files`
  answer in Nova opens with that line, whatever the prefix. Nova tracks about 900 MiB, with
  PNGs, a DLL and sky textures of 2 to 21 MiB. `StepFiles` checks a file's size before it checks
  for a zero byte, so a large binary, which would never be offered, still marks the set as
  partial. The line names no file and no folder, so the step cannot tell whether what it
  searched was whole. Since only text counts against the 64 MiB, and folders are taken in
  ordinal order, the cut more likely falls in `unity/`, last, than in `core/` or `docs/`.

  Proposal: a binary file over the size limit is skipped as any binary is, without the warning.
  A list or search says what was left out only where it falls under the prefix asked, and names
  it: the files over the limit, and the first folder the total cut short.

- **A task was given an address it could not look up.** 2026-12-18, Nova.

  What happened: in one turn Migration asked the person two questions, NOV-PR-5 (why NOV-TK-12
  was declined) and NOV-PR-6 (whether contested sites become an open question of NOV-CN-2),
  proposed NOV-PR-7, and dispatched NOV-TK-14. The brief told the task to note that contested
  sites are "asked as NOV-PR-6". A question lives in the Specialist's conversation on the
  machine, not in the repository, so the task searched for it, found nothing, and reported
  "NOV-PR-6 not found in the repository". It then wrote the address into `manual/migration.md`
  on the brief's word. The person asked where NOV-PR-6 came from. A Specialist's question gets a
  `PR` address like a proposal, so neither the person nor the task can tell from the address
  what it is or where to find it.

  Proposal: a brief that cites a question gives its words, not only its address, and a committed
  document cites no question that is not answered, since the answer, not the question, is what
  the reader needs.

- **A Specialist that waited on the person showed nothing on the plane.** 2026-12-18, Nova.

  What happened: NOV-PR-5, NOV-PR-6 and NOV-PR-7 waited with nothing on the plane to say so. The
  person, 2026-12-18: "the Specialist does not show any pending action state (i.e. like the Desk
  does for actions needed) in the plane, and there's no real indication that the specialist is
  waiting on my input." A Specialist's node is running or waiting and nothing else
  (`WorldView.SpecialistNode`): its open questions and proposals do not mark it. The Desk's node
  waits on the person while a proposal is open (`DeskFeed.Shown`), but not while only a question
  is.

  Proposal: a Desk or Specialist with an open question or proposal waits on the person, and
  shows it as a plan's owner does.

- **One answer settled two questions, and one stayed open.** 2026-12-18, Nova.

  What happened: NOV-TK-12 was declined and NOV-PR-7 turned down, neither with a reason.
  Migration asked why each time, NOV-PR-5 and NOV-PR-8, and held its work until it knew. That is
  what it should do. The person answered NOV-PR-5 for both: "This task dumped everything into
  migration.md and design.md, whereas the behaviour we are looking for is organizing the design
  documentation into a categorized, many-file knowledge repository. The same was true for PR-7."
  Migration took the answer for both, saved it as a rule and said so, but left NOV-PR-8 open. It
  did not list it among what was still open either. Its text already says "If you no longer need
  an answer, take it back", and it has the tool. The person, 2026-12-18: "the specialist could
  have then removed the PR-7 answer as it was effectively closed."

  Proposal: when an answer arrives, the agent checks its other open questions, withdraws those
  the answer settles, and says which, citing the answer. This holds for the Desk and owners too.

- **A Specialist ran on the cheapest model by default.** 2026-12-18, Nova.

  What happened: all ten of Migration's turns ran on `claude-haiku-5-5`. No one chose that.
  Nova's `roleModels` sets `desk` and `owner` to Sonnet and says nothing of `specialist`, as
  `docs/salon/manual/workflows.md` and its example `model-roles.json` ask.
  `ModelSelection.ConversationModel` then falls back to a model named `strong`, and Nova has
  none, so it takes the first model listed, which is Haiku. Salon's own repository names a model
  `strong` and so gets Sonnet.

  Migration's misses were mostly of judgement: it dispatched before surveying, started a batch
  the moment the last landed, proposed a plan in the same turn it asked why its work was
  refused, left a settled question open, and held for a brief that had already landed in its
  definition. The person, 2026-12-18: "Orchestration is a complex task and requires deep
  understanding of the whole picture - Desks and Specialists should be probably on the higher end
  models, not the cheapest."

  Proposal: the agents that orchestrate, the Desk, plan owners and Specialists, run on a strong
  model. The example catalogue and the manual set all three. Where a repository leaves one
  unset, salon does not fall back to whichever model is listed first; it takes the default
  provider's heaviest model and the page says which, or it refuses the turn with the setting to
  add.

  Decided 2026-12-18: the person chose Opus for all three in Nova, and the heaviest model, named
  on the page, where one is unset. Nova's Desk and owners were set to Opus; its Specialists reach
  Opus through a model named `strong` until `roleModels` accepts `specialist` (SAL-TK-543).

- **A Specialist held for a brief that had already landed.** 2026-12-18, Nova.

  What happened: looking back over Migration's ten turns, it kept the person's corrections as
  rules, asked why each time its work was refused, scoped its fix tasks to named files and
  checked what landed. Three things went wrong more than once.
  - **It acted on news before judging it.** Its first turn dispatched before reading a source.
    When NOV-TK-11 landed it started NOV-TK-12 at once, without checking the result against its
    goal, so the dumping into one file went on. In the turn it asked why NOV-TK-12 was declined
    it also proposed NOV-PR-7, which had the same fault, asked a second question and dispatched
    NOV-TK-14: four decisions for the person at once.
  - **It held without a record.** From 14:31 every turn said it was "holding until the revised
    brief", but nothing was open: no question, no proposal. So the plane could not show it
    waiting, and nothing could end the hold.
  - **It was not told its definition changed.** The revised brief was NOV-TK-13's new
    definition, merged at 14:01. A Specialist's standing text is rebuilt from the definition
    each turn, but no event says it changed. At 15:09 it noticed its goal now asked for pages by
    subject, and still said it waited on the brief.

  Proposal, general to every Specialist:
  - A change to a Specialist's definition is news it hears, as activation is, with what changed.
    Its next turn weighs whether its plans and holds still stand.
  - A hold is recorded. A Specialist that waits on something names it as an open question, a
    proposal or a wait on a task, so the plane shows it and the hold ends when that thing
    arrives. It does not hold in prose alone.
  - A landing or a refusal is a point to review. Before dispatching more, the Specialist compares
    what landed with its goal. It proposes no new work while it is asking why the last was
    refused, and brings the person one decision at a time where they depend on one another.
