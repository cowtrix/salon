---
task: 20261128-2000-wording-pass
date: 2026-11-28
stage: 0, the process by hand
description: A pass over every view's words against the language guide, checked twice by another model and mended after each; SAL-TK-12 declined after its hand merge
plans: docs/salon/plans/styles_plan.md, docs/salon/plans/checks_that_fail_unfairly_plan.md
shape: one author (Fable); a verifier (Opus), read-only, twice
stopped: L3 and L4 not ticked; both checks said they do not hold; the mends after the second are unread by another
---

# The wording pass

## Why

The human: "Let's continue with the styling work", after noting "It had stopped at step
implement. Step 'implement' failed and has no loop." as awkward, and that "the context of
selection already makes the subject clear, so we should just say "Stopped at `Implement`"",
to be tied to the principle that words cost the reader.

## What was built

- **The guide.** Rule 0 of `styles/language.md` gains a case: the selection is the
  subject, so a line begins with its state and never with "it".
- **Banners** say what the badge does not: "At `approve`", "By Sean", "575 of 500
  tokens". "Stalled at `implement`" replaces a two-sentence banner.
- **States** are in sentence case in every badge and tag, and the list words a task's
  state as the column does. The list leaves out a badge its group heading already says.
- **One head** in the column for a selected task or step; a link is headed by its kind
  with its state as a badge; an idle Desk has no badge.
- **The engine's reasons** no longer name the step: "No loop to retry", "Loop limit of 3
  used up", "Cannot be done as asked: …", "Conflicts with main in …".
- **Explanations** removed or made hints in the records, the step view, the widgets, the
  folder picker, the bar's panel and the empty pages.
- **Terms**: At limit, Over budget, Note, Unarchive, Not started, Folder.
- **SAL-TK-12** was declined with the reason "Merged by hand as 60a8dc6" and its declined
  tag deleted; the missing move for work taken by hand is open point 7 of the checks plan.

## Checks

- After the last change: UI 2762, Core 894, Engine 831, Mcp 19 and ClaudeCode 96 passed
  in one run; Host had three failures from old words in that run, mended and run alone
  (3 passed). The whole Host suite was not run again after that.
- Seen on the page after the first round of mends: a task at its gate in the column
  (light) and on its own page (dark). Not seen after the second round.
- Two Opus agents each read every view: both judged L3 and L4 as not holding, at
  `466c233` and at `1bbcfb1`. Their faults, what was mended and what is left are under L4
  in the plan.

## Left

- What the second check found and was not mended, listed in the plan.
- L5 (a test that holds the labels to the guide) is not begun, so nothing but the tests'
  own strings keeps these words in place.

## Friction

- **Each check finds another layer, again.** The first found words; the second found
  where one view nests in another and says a thing twice. Neither could have been ticked
  honestly, and a third read would find more. The step as written ("every view has had a
  pass") has no edge; it needs splitting into things that can be seen to be true.
- **The tests hold the words.** Each round of wording broke between 14 and 107 tests that
  assert literal text, and mending them took longer than the wording. A label test (L5)
  and fewer literal strings in the others would make the next pass cheaper.
- **Words written by the engine are stored.** A reason sentence is in a task's events
  for good, so rewording helps only new tasks. Showing the cause as data is the mend, and
  is a change to the events, not to the page.
- **The checker's list was the worklist.** Asking for every fault with its line and a
  wording, not examples, made the second round quick to apply.
