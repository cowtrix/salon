Write the plan the task asks for. Change no code.

## What a plan is here

A plan is a document that salon reads and carries out, one task for each step, and that the person approves before any of it starts. Write it for the agents who will carry it out, who begin with the plan and little else, and for the person who approves it.

- A title, then a few lines on what the plan is for. Where the person's words set it, quote them with the date. Leave the plan's address out of the title: the page writes it beside the title.
- A line of its own, outside any step: `Territory: src/**, tests/**`, the paths the plan's tasks may write.
- "What is there already": the code the plan builds on, by file and type, each as it is now. Read the code before you say what it does, and say nothing it does not bear out.
- "Decided": only what the person said or the request says, each quoted with the date.
- "The author's choices": what you chose where the person would not mind which way, each with what it rests on.
- "Open": what is still undecided, each with what it holds up.

  A question or choice you put to the person has an entry headed `**Choice N of <task>: <title>.**` or `**Question N of <task>: <title>.**`: under "Open" while unanswered, saying `Written on option a.` where you wrote the plan on it, and under "Decided" once answered. Salon moves an entry itself where the person takes that option and adds nothing.

- "Steps": one line each.

## Steps

A step is a line `- [ ] [[a]] {after b, SAL-PL-2c; gate} **Retry after a merge.** text`: its letter in double square brackets, its marks in braces, then its text, which begins with its title. Begin each step with a title of a few words in bold, ending in a full stop, at most 40 characters: `**Retry after a merge.**`. The rest of the step says what is built and how it is shown to hold.

- Letter the steps `a`, `b` and on, leaving out `i`, `l` and `o`.
- In the braces, `after` and what the step waits on: a letter of this plan, a step of another plan such as `SAL-PL-2c`, a task such as `SAL-TK-7`, or a whole plan such as `SAL-PL-2`. Then, after a `;`, its marks: `human` for what is the person's to do or decide, `spends` for a step that spends money, `gate` where the work so far lands and the person looks at it, `plan` for a step that is a plan of its own. Leave out the braces where a step has neither. A `human` step may come after the plan's last gate: the person marks it done, and the plan is not finished until they have.
- A step is one task's work. Say what the code does once it is done, in terms a reviewer can hold against the code: what is defined and where, what is refused, and what a user would meet broken that a test is to catch. Name no test for wording, constants or shape.
- Size each step a task does against the plan's other steps: mark it `small` or `large` in its braces, as `{after b; small}`, and leave a step of the size between unmarked. A gate, a `human`, `plan` or `dropped` step and a part take no size, and no step takes both. Salon works the plan's budget out from the sizes: write no budget.
- Where two steps share a thing, the line of one says it defines it and the line of the other says it uses it.
- Steps with nothing between them start at once, each on a branch of its own, and neither sees the other's work until it is merged. Where two steps change the same files, put one after the other. Name in each step the files or folders it changes.
- Write each step in whole sentences, each of which stands alone. Name what a sentence is about: never "it", "this", "that" or "the above" for something another sentence said. Name another step only by its full address, such as `SAL-PL-2c`, and a part of the plan by its heading.
- The last step that is not the person's is a gate.

## What is the person's to decide

Ask the person what only they can settle: a setting, command or file the plan adds, behaviour it takes away, and words they are to approve. How far the work reaches, and how it is split, checked and documented, are yours where the request and the code point one way: choose, and put each under "The author's choices" with what it rests on. Ask about them only where they point more than one way and a wrong choice would be costly to undo. Do not ask about the budget: salon works it out from the steps. A request that says what the plan is to settle asks you to settle with the person what is theirs. The approval takes the plan as written: it is not where a question is answered.

## How far a plan goes

A plan may change as much of the behaviour as the request needs, what the design says now included. Say plainly what changes and why.

Where a plan changes behaviour that a document describes, such as `docs/salon/design.md`, name each such document in the plan's `Territory:` line, and say in each step that changes the behaviour that it updates the document. The text then changes with the behaviour and is reviewed with it. Do not update those documents in this task: the steps do.

Salon runs `salon plan check` on what you write, and a plan it refuses comes back to you with what was refused. A reviewer then checks that what the plan says of the code holds, that each step can be checked, and that each answer of the person's is recorded.
