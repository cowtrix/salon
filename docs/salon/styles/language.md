# Language style of salon

Part 1 is what the page says. Part 2 is what the documents say. Part 3 is what salon tells its
agents. Parts 1 and 2 are different styles, and part 2 must not reach the page. Every
rule is in force for whatever a change adds or touches. Rules marked **(holds)** described the
whole page when this was written; older words that break another rule are no precedent.
The person, 2026-11-28, of the rules and the terms: "the L3 language pass all looks good."
Drawn from an inventory of about 565 strings in `src/Salon.UI` and the labels `Salon.Core`
gives it.

## 1. The page

### What is shown

The person, 2026-11-28: "words cost mental load for a human to read", and "the purpose of
the UX is to show data, *not* to explain it. Explaining the data and usage should be the
role of tooltips."

0. **Every word is a cost.** A word is on the page only if the view is worse without it.
   **A thing is named once in a view**: where a heading, a crumb or a mark already says
   what something is, nothing below says it again.
   - Wrong, with the Desk selected: the crumb "Desk", the kind "Desk", the title "Desk",
     and "About the Desk".
   - A label is dropped where the value says what it is: a state badge needs no "State".
   - An icon with a hint replaces a word where the icon is one people know.
   - The selection is the subject. A line about what is selected begins with its state and
     never with "it" or the thing's name: "Stopped at `implement`", not "It had stopped at
     step implement." (The person, 2026-11-28: "the context of selection already makes the
     subject clear".) The same goes for a word the value already carries: "step" before a
     step's name.
1. **State and controls first; explanation when asked.** A view carries no sentence that
   says what a thing is or how salon works. That goes behind a hint (`data-tip`), a
   disclosure (one that passes visual.md rule 17), or the documentation. (The person, 2026-11-26: a paragraph saying what a
   Desk is "goes against our philosophy of progressive disclosure".)
   - Right: what a Desk is, as a hint on an icon beside its name.
   - Wrong: "No summary yet. It is written when the task reaches its final gate, or ends
     before it." Right: "No summary yet."
2. **A sentence stands unasked only when it says what is wrong or what pressing a button
   will end.** What a thing is, how it is used and why it is empty are hints.

Two rules besides, for every text on the page: reports, confirmations, suggested acts and
the toolbar.

- **A text says only what differs this time.** What is always true of an act goes in its
  tip or the manual, never beside the live facts. No fixed sentence stands beside a
  verdict, a finding or a figure.
  - Right: "Revert 11 steps?". Wrong: "Revert 11 steps? The work is kept under a tag."
  - The person, 2026-12-14: "This is an example of a dynamic/static message friction."
- **An agent's words to the person are data for a form.** The agent gives short fields,
  and salon draws them: a verdict, findings with a kind, a title and a detail that opens.
  Salon adds the figures from its own data, and reads nothing out of prose.
  - The person, 2026-12-14: "agents can underestimate the mental cost of a human reading
    large paragraphs of text, or even just a sentence, compared to a structured UX object".

### Labels

3. **A field's label is a noun phrase of one to three words**, never a sentence, a
   question or a clause. (The person: "Run Location", not "Where it would run".)
   - Wrong: "Is given the result of". Right: "Input from".
4. **No colon after a label.** (holds)
5. **Sentence case everywhere**: headings, labels, buttons, tabs, states. Only the first
   word and names are capital. (holds for headings, labels and buttons)
6. **Names that keep a capital**: Desk. `salon` is lower case. A kind of thing (task,
   step, gate, board, repository) is lower case within a sentence.
7. **Standard interface words** where one exists: Default, None, Cancel, Close, Details,
   Options. Not "as configured", "the repository's own".

### Buttons

8. **A button is a verb, or a verb and its object**: "Approve", "Add repository". No
   article ("Reject task", not "Reject the task"), no "it" or "this" ("Keep open", not
   "Keep it open").
9. **The same act has the same word wherever it is offered**, and the button's word is the
   command's word. See Terms.
10. **A button that asks again before acting ends in "…"**; the one that then acts names
    the act in full. (holds for "Reject…")
11. **A symbol alone is a button only with a hint and a spoken name.**

### States

12. **A state is one word or short phrase, the same everywhere, sentence case**: on a
    badge, in a list, in a hint, when spoken. Today "Waiting on you" is capital in 14
    places and lower in 5, and badges on widgets are lower case.
13. **One word for one state.** See Terms.

### Messages

14. **A full sentence ends with a full stop; a fragment does not.** Labels, buttons,
    states, placeholders, legend entries and command help are fragments. (holds, except
    hints: 12 with a stop, 26 without)
15. **A hint is a fragment unless it needs two sentences.**
    - **A hint opens with a fact and names its subject.** It never says "it" and never
      says what something does not do.
      - Wrong: "The repository's agent. It proposes tasks and starts none without
        approval."
    - **The hint of a long-standing agent gives its powers and its responsibility.** A
      Desk, a Specialist or a plan owner. The person, 2026-12-23: "Powers and
      responsibility - that is how we should summarize the long-standing agents, i.e.
      Desks, Specialists, and Plan Owners."
      - Right: "Powers: reads the repository, proposes tasks, puts choices to you.
        Responsibility: repository-level orchestration, project management, holistic
        design."
16. **Empty states are "No <things> yet."** or "Nothing <done> yet.", and say nothing
    more. (holds mostly)
17. **A refusal says what cannot be done and, if there is a way, the way**, in one or two
    sentences, the same words for the same refusal. Today: "This cannot be answered here."
    and "That cannot be answered here."
18. **The reader is "you"**, never "a user" or "the user". Salon does not say "I" or "we".
    What is selected is not "it" either: see rule 0, the selection is the subject.
19. **A placeholder is an example or a short prompt of at most four words**, and never
    the only label a field has.
20. **What the person typed is quoted in straight single quotes.** (holds)
21. **"…" is the one character**, for work under way and for cut text. (holds)

### Numbers and time

22. **Counts agree in number**: "1 event", "2 events". Today "1 events" can be shown.
23. **Tokens** below a million have thousands separators: "999,999 tokens". From a
    million they read in millions with one decimal, "12.4M", and from a billion in billions,
    "1.2B". The decimal is cut, not rounded. The exact figure of a shortened count is in its
    tip. An amount that a button adds or a field takes is exact. (holds)
24. **A duration** is "under 1s", "42s", "3m 5s", "2h 10m", with no space before the unit.
    Today tool calls show "4.2 s".
25. **A time** is 24-hour local `HH:mm:ss` where seconds matter and `HH:mm` elsewhere; a
    date is `yyyy-MM-dd`. (holds) The usage page keeps its own zone and does not say
    which; it should.
    **An age** stands for the time of a message in a conversation, and of figures that
    were asked for: "just now" under a minute or ahead of the clock, then "1 minute ago",
    "5 minutes ago", "1 hour ago", "2 days ago", cut and not rounded. From seven days on it
    is `yyyy-MM-dd HH:mm`. A message's exact date and time, with seconds, is in the tip.
26. **No value is "–"**; facts on one line are separated by " · ". (holds)
27. **A change or a comparison names what it is against**: "12k over estimate", never "+12k"
    alone. Figures in a column use tabular numerals.

### Terms

One word for each thing. The first column is the word; the second is what it replaces on
the page today.

| Use | Not |
|---|---|
| Decline (end a task that waits or runs, at a gate too; turn down a proposal or a plan change) | Stop task, `abandon`; Reject |
| Revert (turn down a plan's landing: the plan's branch is set back) | Discard, Reject |
| Send back | revise, "Have the work changed" |
| Retry | Try again |
| Resume | Go on, Carry on |
| Archive, Unarchive | bring back, left out |
| Add repository, Remove repository | Remove from salon, "is listed" |
| Repository (the thing), folder (where it is on disk) | repo |
| All tasks | Everything |
| Step (any node of a workflow), gate (a step that waits on you) | "at gate X" beside "at step X" for the same place |
| Attempt (one run of any step, a gate's too) | Opening, Opened once |
| Author, Review, Check, Gate (kinds of step) | Verify, Human gate, "Agent that writes" |
| Not started | Waiting (for a step not begun), not begun |
| Running | Under way |
| Waiting (held by something other than you), with its cause: "waiting: a free place" | Running for what has nothing at work, "Waiting to merge", "Waiting to start", "queued" as a state |
| Waiting on you | Awaiting decision, waits on you |
| Stalled | "Nothing is working on this task" as the state's name |
| Budget (a task's), limit (a repository's) | Over budget / Stopped for budget / At the limit used for one another |
| At limit (stopped by the repository's limit), Over budget (stopped by its own) | Stopped at the repository's limit |
| Usage | Spending (the route is `/usage`) |
| Note (what you send an agent with a decision) | Reason, where it is the same field |
| Message, Reply, Send | Say |

## 2. The documents

Plans, the design, concept tickets, task summaries and commit messages.

1. Plain sentences, the subject first. No headings in a summary beyond the ones its form
   gives.
2. What the person said is quoted in their words with the date.
3. What was observed is told apart from what is proposed or guessed.
4. A commit message is under 100 words, says what changed in function, and credits no
   agent.
5. A code comment states what cannot be seen in the code beside it: an invariant, a
   constraint, a consequence. Not how the language works, not the history of a decision,
   not a bare reference to a plan.

## 3. The texts salon gives agents

Part 3 is for the templates of `src/Salon.Core/Texts/`, the texts that salon builds in code, and
the briefs that agents are given. An agent reads each word literally and cannot ask what a word
means.

### Words

1. **One word has one meaning.** A term is a word in a Terms table of this file, or the name of
   a concept in `docs/salon/concepts/`. Use a term only in the meaning of the term. Use another
   word for any other meaning.
2. **One thing has one name.** Use the same name for a thing in every text. Say "the person",
   never "the user".
3. **Name a technical act by its term, not by a phrasal verb.** Say "merge", not "take in". Say
   "escalate", not "go up". A term that is a phrasal verb, such as "Send back", stays.
4. **Use "hold" only for a gate.** For other meanings, say "contains", "is true", "keeps from
   starting" or "checks against".

### Sentences

5. **An instruction has at most 20 words.** A sentence that describes has at most 25 words. A
   code span, a placeholder (`{{name}}`) or an address counts as one word.
6. **A sentence over the limit becomes a list or two sentences.**
7. **Leave no word out.** Repeat a verb that an earlier part of the sentence gave. Write
   "`step` is the step, and `text` is the brief". Do not write "and `text` the brief".
8. **A sentence gives at most one instruction.** Do not join two instructions with "and". Do
   not put an instruction inside a sentence that describes.
9. **The condition comes first**: "Where a check fails, call `mend`."
10. **Use no semicolon.**
11. **A condition begins with "if", "where" or "when".** Do not invert a condition: "were no
    gate reached", "had the branch no …" and "should it fail" are wrong.

### Names

12. **A sentence names what the sentence is about.** Where another sentence named a thing, do
    not write "it", "this", "that" or "the above" for the thing. Rule 12 is for agents' texts and
    for briefs.
13. **Name a plan's step by its full address**, such as `SAL-PL-5f1a`. Do not write "step f of
    SAL-PL-5".

### Status lines

A status line is a line that salon words itself to tell an agent what happened.

14. **A status line has the subject's address, the act, then the object's address.** Write each address bare, with
    no square brackets. Name a task with no address by its id. Name a cause or a wait by its address. Leave out a
    cause that gives the agent nothing to act on. Write an instruction apart from the facts. The form of a status
    line is the exception to rule 7.

    | Before | After |
    |---|---|
    | Proposal SAL-PR-210 started as task SAL-TK-1284; what it waited on has merged. | SAL-PR-210 Started as: SAL-TK-1284 |

### Terms

The words in the first column have the meanings in the second column. The third column gives
the words that a term replaces. Where an agent's text names an act or a state of the page, the
Terms table of part 1 also applies.

| Use | Meaning | Not |
|---|---|---|
| Person | The human who decides what salon does | user |
| Agent | A model that salon runs to do a step, or to be a Desk or an owner | |
| Desk | The agent of a repository that the person talks to | |
| Owner (SAL-CN-12) | The agent that looks after one approved plan | |
| Task (SAL-CN-2) | One piece of work, run through the steps of a workflow | |
| Step (SAL-CN-8, for a plan's step) | One part of a workflow or of a plan | |
| Gate (SAL-CN-10) | A step where work waits until the person decides | |
| Hold | What a gate does to work that waits for the person | |
| Landing (SAL-CN-10) | The work that a gate carries to the repository's branch when the person approves the gate | |
| Plan's branch (SAL-CN-9) | The branch where the tasks of an approved plan are merged | |
| Territory | The paths that the tasks of a plan may write | |
| After | What a step waits for before the step starts | |
| Brief | What the owner tells the agents of a step's task | |
| Mend | A task that repairs a plan's branch | |
| Correct | Repair a file or a text | mend |
| Merge | Bring the commits of one branch into another branch | take in |
| Escalate (SAL-CN-3) | Pass work that is stopped to the person or agent above | go up |
