# A pass over the page's wording

Every string of more than five words that the page shows was read, and about forty were
cut. By hand.

## What was asked

"I note that we've put a label underneath the desk notes of 'The Desk's own notes (kept by
the Desk across tasks; they belong to no task)'. Refer to our language guidelines - this
is clearly overly expository and explanatory. The user learns what notes means, and the
meaning is not that complex. Let's perhaps do an overall pass here, because agentic coding
seems to be unable to resist bending these language rules and ignoring the nuances of
human attention (words cost vastly more brain power for humans to read than agents to
read)." (the human, 2026-12-01)

## What was found

- The line under "Notes" was the heading of the notes in the Desk's standing text, written
  for the agent and passed to the page with the notes.
- Most long text was already in tips or behind a disclosure. Few sentences stood on a
  view; many tips and many of the bar's answers ran to two sentences.
- The rule was only in the author's own memory, where no agent of salon reads it.

## What was done

- The Desk's notes show "Notes" and the notes. The agent's heading is no longer drawn.
- On a view: "No notes yet.", "Log cut short.", "Approving grants unrestricted web
  access.", and the like, in place of fuller sentences.
- The bar's answers are one short sentence: "Recipient changed. Check, then send again.",
  "Read-only server.", "Name a task to unarchive."
- Tips are a few words: "Merge into the current branch", "Run the failed step again",
  "Starts on approval", "All repositories".
- The plane's key: "Task: sign is state, ring is progress", "Small task: finished".
- `CLAUDE.md` has the rule under "The page", so an agent working on the page is given it.

## Checks

- `dotnet build`: clean.
- First tier: 5,560 passed, none failed, with the plane's change in the same tree.
- No verifier read this. It changes words only, and the tests that quote them.

## Known and left

- Strings built from parts, and the words a task's state is given in `Format.cs` and
  `ReportWords.cs`, were not read one by one.
- What salon's commands print was not part of this.
- Messages that come from the engine and are shown as they are, such as why the Desk's
  notes cannot be read, are as they were.
- The human has not yet read the result on the page.

## Friction

- The rule had been given on 2026-11-26 and kept by the author alone. Two plans of page
  work by salon's agents since had no way to know it.
- A string made for a prompt was reused on the page because it was to hand. Nothing marks
  text as written for an agent.
