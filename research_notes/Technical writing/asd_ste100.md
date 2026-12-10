# What ASD-STE100 could teach salon's writing

Written 2026-12-10. Research and recommendation only: nothing here is adopted yet.

## 1. Summary

Salon's style already agrees with much of Simplified Technical English (STE). It keeps
articles, uses no contractions, uses few "-ing" forms, puts the condition first in
instructions, and bans "it" for something another sentence said, in plan steps. Its refusals
already say what is wrong and what to do.

It drifts from STE in five ways that matter:

1. **One word has many meanings.** "Hold" has at least six senses in the documents and the
   agents' texts, and one of them is now a state on the page ("held by a gate"). Other plain
   words carry private technical meanings: "land", "take in", "stand", "go up", "mend".
2. **Sentences are long.** In the concepts, 30% of sentences are over 25 words and 10% are
   over 40. In the plans, the slowest tenth of sentences are over 41 words.
3. **Words are left out.** Salon often drops a repeated verb ("`settle` the seconds a page is
   given before its picture"). STE forbids this.
4. **Series and conditions are packed into one sentence** where STE would use a list.
5. **The passive hides who acts.** In the concepts about four sentences in ten are passive.
   For an orchestrator, who acts (the person, salon, the owner, an agent) is often the point.

STE's controlled dictionary, its American spelling and its ban on most "-ing" forms do not
fit salon. Its rules on word meaning, sentence length, lists, omitted words and voice do.

The recommendations are in section 6, ranked. Most are checkable in part by a first-tier
test over `src/Salon.Core/Texts/*.md`, and by an advisory report over the documents.

## 2. What ASD-STE100 is

STE is a controlled language for technical documentation. AECMA made it in the 1980s for
aircraft maintenance texts that readers who are not native English speakers must
understand. The first guide was released in 1985. ASD maintains it through the Simplified
Technical English Maintenance Group (STEMG). It has been free since Issue 6 (2013), and a
copy is had by request from ASD. [Wikipedia][wiki]

**The current issue is Issue 9, of 15 January 2025.** [ASD news][asd9], [tcworld][tcw]

- It is now a standard, not a specification. Its title matches the trade mark.
- It adds no rules. It rewords 31 of the 53 rules for clarity.
- It updates 555 dictionary entries.
- "Technical name" becomes "technical noun", and "technical verb" becomes "technical verb
  (term)", to agree with ISO 1087-1:2019. New subject fields are added under rule 1.5, and
  the technical verb categories under rule 1.12 are restructured.

### The rules

The specification has two parts: writing rules and a dictionary. The rules are in nine
sections. The numbering below is from a checker's public list for Issue 8
[simplified-english.co.uk][se8]. Issue 9 kept the rules and reworded some, so the numbers
are likely the same, but I could not confirm this.

| Section | What it says |
|---|---|
| 1 Words | Use approved words only, in their approved part of speech and their one approved meaning. Technical nouns and technical verbs outside the dictionary are allowed in set categories (1.5, 1.12). One technical name for one thing (1.11). No slang or jargon as a technical name (1.10). American spelling (1.14). |
| 2 Noun clusters | No more than three nouns in a cluster. Keep articles and demonstratives before nouns (2.3). |
| 3 Verbs | Only approved verb forms: infinitive, imperative, simple present, simple past, simple future, and the past participle as an adjective. No complex verb structures with helping verbs (3.4). "-ing" only as a technical noun or modifier (3.5). Active voice (3.6). |
| 4 Sentences | Short and clear (4.1). Do not omit words or use contractions to make a sentence shorter (4.2). Use a vertical list for complex text (4.3). Use connecting words between related sentences (4.4). |
| 5 Procedures | At most 20 words in a procedural sentence (5.1). One instruction per sentence (5.2). Use the imperative (5.3). Put a condition or descriptive opening first, then a comma, then the command (5.4). A note gives information, not an instruction (5.5). |
| 6 Descriptive writing | At most 25 words in a descriptive sentence. Give information gradually. One topic per paragraph, and at most six sentences in a paragraph. |
| 7 Safety instructions | Approved words for the level of risk. Start with a clear command or condition. Say the risk or the result. |
| 8 Punctuation and word counts | Standard punctuation, no semicolons. Rules for how lists, colons and parentheses count in the word limit. |
| 9 Writing practices | Write a different construction where a rule cannot be met (9.1). Use each word correctly. No phrasal verbs (9.3). Keep terms consistent (9.4). |

The dictionary has about 900 approved words (some sources say 875). Each has one part of
speech and one meaning. For example, "close" is a verb for a door or a circuit, so "near" is
the adjective. "Follow" means "come after", so "obey" is used for instructions. "Make sure"
is approved, and "verify", "check", "confirm" and "ensure" are not.
[Wikipedia][wiki], [TechScribe][ts]

ASD says STE is not meant to be used alone: it is used with a style guide and the other
specifications of a project. Its own FAQ asks "Can STE be used alone? No." [Wikipedia][wiki]

## 3. How well it works outside aerospace

**Use.** STE is required by ATA i2200 and S1000D. ASD reports that about 64% of Issue 8's
users (December 2024) were outside aerospace and defence, in fields such as automotive,
energy, medical devices and pharmaceuticals. Nearly 1,000 copies of Issue 9 were given out
by March 2025. [Wikipedia][wiki] ASD's paper on STE and artificial intelligence says Issue 9
has passed Issue 8's lifetime downloads in much less time. It puts much of the growth down
to interest from AI and from readers in computing and research. [ASD AI white paper][asdai]

**Evidence of effect.** Controlled studies are few and old.

- A 1995 study in the *Journal of Technical Writing and Communication* (vol. 25,
  pp. 347–369) compared Simplified English with ordinary English. Readers who were not native
  speakers seemed to gain more. Reading and test times were about the same. The difference
  between groups could not be tested, because the groups were of very unequal size. I could
  not confirm the authors from the search result. [UBC catalogue][ubc], [citation][jtwc]
- A 1998 thesis at the University of British Columbia, with 41 technicians who were not
  native speakers, found no significant overall difference in comprehension. Readers with
  lower reading levels seemed to gain more. [UBC catalogue][ubc]
- Writers find STE hard to apply correctly. Untrained writers have standardised wrong uses
  of approved words. A checker that is trusted blindly does not make good text.
  [Wikipedia][wiki]

**Software documentation.** I found no study of STE on software documentation. The public
sources on software writing give the same advice in a softer form: short sentences, one
idea in a sentence, and a consistent term for a thing. [Google technical writing][goog]
TechScribe notes that STE's ban on synonyms limits expression, and that a site's own text
may break the dictionary for good reasons. [TechScribe][ts] A tool vendor says that a
product's own terms can be more than half of a custom dictionary. [I'd Rather Be
Writing][irbw] That is salon's case: its concepts are its words.

**Text written by or for LLMs.** The evidence is thin.

- A master's thesis at Gothenburg (2025), done at Saab, fine-tuned Mistral-7B-Instruct on
  technical procedures. Experts preferred the fine-tuned model's output 68% of the time. In
  their comments the fine-tuned model kept to STE better and invented less. It is a thesis,
  with a small, qualitative evaluation. [Nieminen 2025][saab]
- An open-source agent skill, SimpleEnglish, prompts models with STE-style rules. It reports
  that defects such as bold and em-dashes in chat replies fell by 95%, and that a linter's
  violations in documents fell by 78%, on claude-sonnet-4-6. Its own caveats: Claude models
  judged Claude's output, the document results are from single runs, and the word checks need
  a dictionary it does not ship. It measures conformance to the rules, not whether a reader or
  an agent understood better. [SimpleEnglish][se]
- A blog post argues that STE-style prompts give output that is easier to check, and that
  documents in a controlled style retrieve better. It gives no measurements, and its author
  sells a plugin. It says the style fits procedures and descriptions, and does not fit text
  where caveats are the content. [Menon Lab][menon]
- A 2024 EMNLP Findings paper (SpeciaLex) tests whether LLMs keep to custom word definitions,
  with STE as a motivating case. [ACL Anthology][speciale]
- ASD's paper on AI is about governance: transparency, accountability and limits on use. On
  its public page I found no guidance on prompting with STE. [ASD AI white paper][asdai]

**What I conclude.** No source shows that STE-style instructions make an agent follow them
better. The plausible gains for salon are the general ones: fewer readings of a word, fewer
steps hidden in one sentence, and an actor named for each act. Salon can measure this
itself, with its evals (section 6, "How to know it helped").

## 4. Salon's text against STE

### What I measured

A script split the Markdown into sentences, counted a code span as one word, and left out
tables, headings and code blocks. The passive count is a crude pattern ("is/was/be" and a
past participle) and over-counts a little. Treat the figures as a rough picture.

| Text | Sentences | Median words | 90th percentile | Over 20 | Over 25 | Over 40 | Passive, roughly |
|---|---|---|---|---|---|---|---|
| `docs/salon/concepts/` | 244 | 20 | 39 | 46% | 30% | 10% | 42% |
| `docs/salon/manual/` | 91 | 17 | 33 | 37% | 22% | 5% | 33% |
| `docs/salon/styles/` | 142 | 14 | 27 | 25% | 15% | 1% | 19% |
| `src/Salon.Core/Texts/` | 140 | 17 | 33 | 29% | 16% | 3% | 16% |
| `docs/salon/plans/SAL-PL-*.md` | 2051 | 17 | 41 | 40% | 27% | 10% | 28% |
| task summaries | 9780 | 17 | 51 | 42% | 33% | 16% | 23% |

Per thousand words, with code spans removed: semicolons 6 in the concepts, 7 in the manual, 2
in `Texts/`, 12 in the plans. "-ing" words: 10 to 12 in each, which is low for English.

### Where salon already follows STE

- **Articles are kept.** Salon does not write telegraphic English (STE 2.3, 4.2), except on
  the page, where language.md rule 8 drops them from buttons on purpose.
- **No contractions** anywhere I sampled.
- **Few "-ing" forms**, and states are mostly past participles: "Not started", "Stalled".
- **Condition first** in the agents' instructions (STE 5.4).
  `src/Salon.Core/Texts/questions.md`: "Where you lack something only the person has, such as
  what they intend, a requirement or a preference, call `{{ask}}`."
- **Pronouns.** `src/Salon.Core/Texts/plan.md`: "Name what a sentence is about: never "it",
  "this", "that" or "the above" for something another sentence said." This is stricter than
  STE, and it matches the person's rule for plan steps.
- **One term for one thing on the page.** The Terms table in `docs/salon/styles/language.md`
  is STE rule 1.11 in all but name: "Retry", not "Try again"; "Resume", not "Go on".
- **Refusals** follow STE's section 7 shape, the condition and then what to do.
  `src/Salon.Engine/DeskRoom.cs`: "That is {n} characters, and a note may be at most {limit}.
  Keep what the next session cannot read for itself."
- **Short instructions** where the text is new. `src/Salon.Core/Texts/step-worktree.md`: "You
  work in a worktree: a copy of the project made for your step from the task's branch."

### Where salon drifts

**One word, many meanings (STE 1.3, 1.11, 9.4).** "Hold", "holds" or "held" appear 286 times
in the concepts, manual, `Texts/` and the active plans. Its senses:

| Sense | Example |
|---|---|
| contains | "Your worktree holds the merge of that branch into your work" (`Texts/step-conflict.md`) |
| is true | "What the plan says the code does now holds." (`Texts/review-plan.md`); "Rules marked **(holds)**" (`styles/language.md`) |
| blocks | "an escalation about the branch, which holds the plan only at that gate" (`concepts/SAL-CN-10-gate.md`) |
| delays | "approved and not yet merged, or held up on the way there" (`manual/page.md`) |
| compares against | "the reviewer holds it to the code" (`manual/workflows.md`); "hold it to these" (`Texts/review-plan.md`) |
| keeps for a time | "held two minutes once its turn comes" (`manual/server.md`) |
| a page state | "held by a gate" (`manual/page.md`, SAL-PL-24) |

The last sense is now a term on the page. The others make it harder to read and harder to
search for. Other plain words carry private technical meanings that a new reader or a new
agent cannot guess: "land" (merge a plan's branch at a gate), "take in" (merge the
repository's branch into the plan's), "stand" (stay valid), "go up" (be escalated further),
"stretch" (the steps before a gate). "Mend" is a kind of task in `concepts/SAL-CN-10-gate.md`,
and also the word for "repair this file" in refusals: "cannot be understood. Mend it or delete
it." (`src/Salon.Engine/ArchivedTasks.cs`).

Two names for one actor: the agents' texts say "the user" 13 times, in `step.md`,
`plan-first.md`, `step-place-desk.md`, `step-place-mend.md` and `step-place-plan.md`, and "the
person" 31 times, in `plan.md`, `questions.md`, `answers.md`, `asked.md` and
`review-plan.md`. An agent given both may think there are two people. The concepts say only
"the user".

One kind, two names: language.md names a kind of step "Review", not "Verify", but a
validator message says "Author step '{id}' changes files but no later Verify step verifies
it." (`src/Salon.Core/Validator.cs`).

**Long sentences (STE 4.1, 5.1, 6).** `docs/salon/concepts/SAL-CN-2-task.md`, 56 words:

> A merge that would conflict, or would overwrite changes in the working tree, or into a
> checkout with a merge, rebase, pick or revert of its own under way, is not begun; the task
> then shows "Not merged" with the reason and waits until `salon merge` or the page's Merge is
> used, or the branch is merged by hand and `salon merge` is told.

`src/Salon.Core/Texts/review-plan.md` has a sentence of 76 words in one bullet, starting
"A choice of the author's there is a finding". The step SAL-PL-24a is a single paragraph of
about 440 words.

**Series packed into a sentence (STE 4.3).** `docs/salon/plans/SAL-PL-24-a-reached-gate-shows-what-it-holds.md`:

> Otherwise `Ready` returns each unticked step or part that salon is to do, that is no gate
> and no `plan` step, that has no parts, that was approved, that no waiting change touches,
> that no task has begun on, and whose afters are met.

Seven conditions in one sentence. A reviewer must hold each one against the code, so each
one should be a line.

**Words left out (STE 4.2).** `docs/salon/manual/workflows.md`:

> `{home}` is an empty folder made for the call, `settle` the seconds a page is given before
> its picture, `browser` the browser's executable where salon is not to look for one, and
> `claims` what a call claims of the machine.

`src/Salon.Core/Texts/questions.md`: "Give `question` the question, `background` what they
need to answer it, and `blocks` which part of the plan waits on the answer." The style guide
does it too: "Part 1 is what the page says, part 2 what the documents say."

**Inverted conditions and complex verbs (STE 3.4).** SAL-PL-24a: "each step or part that
`Ready` would return were no gate reached and had the plan's branch no `Owed`,
`TookInEscalation`, `TaskEscalation` or `Conflict`." `Texts/questions.md`: "unless a plan
written on it would be wasted were the person to choose otherwise."

**Passive that hides the actor (STE 3.6).** `docs/salon/concepts/SAL-CN-10-gate.md`: "When
they pass the landing is recorded in the plan's log as shown, and when one fails none is and
it is an escalation about the branch". Who records, who escalates? The reader must know that
salon does.

**Pronouns outside plan steps.** The rule in `Texts/plan.md` is not applied to the manual or
the concepts. `docs/salon/manual/workflows.md`: "Such an author, and the reviewer of nothing
but such authors, is offered no `build`, `test` or `report`. That is so of a task of no plan:
in a task of an approved plan the author writes the plan's territory instead". The person's
own address rule is broken in a brief the Desk wrote: "Build step a of plan SAL-PL-24", not
"Build SAL-PL-24a" (`docs/salon/tasks/20261210-1219-reviewed/summary.md`).

**Long paragraphs (STE 6).** The "Rules" section of `SAL-CN-10-gate.md` opens with one
paragraph of seven sentences and about 200 words, on at least four topics: when a gate is
reached, the landing's checks, when a gate is withdrawn, and checks for landings only. Its
sixth sentence opens "It is withdrawn", where "it" is a gate named two sentences before.

**Phrasal verbs (STE 9.3).** Salon likes them: "take in", "go up", "set back", "moved up",
"held up", "look after", "work out". Some are terms on purpose ("Send back" in the Terms
table). The rest are where most of the private meanings live.

**"Of" chains in place of noun clusters.** STE limits clusters to three nouns. Salon avoids
clusters, but it stacks "of" phrases: "the checks of its merge", "an escalation of the
branch", "what a call claims of the machine", "a step of another plan such as `SAL-PL-2c`".
Two "of" phrases in a row are usually fine. Three slow the reader.

## 5. Each STE rule against salon's three readers

The three readers:

- **The person**, reading the page or the documents.
- **Prompted agents**, reading `src/Salon.Core/Texts/*.md` and the briefs and step lines they
  are given. They read every word, take each word literally, and cannot ask what a word means.
- **Writing agents**, writing plans, summaries, commit messages and briefs. Their output is
  read by the person and by the next agent.

| STE rule | Person | Prompted agents | Writing agents | Verdict |
|---|---|---|---|---|
| One meaning per word (1.3), one name per thing (1.11, 9.4) | Fits: a term that means one thing can be learned once | Fits best: an agent takes "hold" in whatever sense its training favours | Fits: a plan's words are read again by agents | **Adopt**, for salon's own terms and the words near them. Not as a dictionary of 900 words |
| Approved dictionary only (1.1) | Does not fit: the documents need the full language | Does not fit: code names, file paths and SAL-CN terms are most of what matters | Does not fit, and costs a lot to keep | **Do not adopt.** Keep the Terms table, extend it to the documents |
| Technical nouns and verbs (1.5, 1.12) | Fits as an idea: salon's concepts are its technical nouns | Fits | Fits | **Adopt the idea**: a SAL-CN concept is a technical noun, used in its one meaning |
| American spelling (1.14) | Conflicts with the house rule | | | **Do not adopt.** British spelling stays |
| Noun clusters of three at most (2.1) | Salon rarely clusters | | | **Already met.** Watch "of" chains instead |
| Keep articles (2.3, 4.2) | Fits in the documents; the page drops them on purpose | Fits | Fits | **Already met**, outside buttons |
| Simple verb forms, no complex verb structures (3.1, 3.4) | Fits | Fits: "were no gate reached" is easy to misread | Fits | **Adopt in part**: no inverted conditions. Keep the present perfect and modals where they carry meaning |
| "-ing" only as noun or modifier (3.5) | Would fight page states such as "Running" and "Waiting on you" | Little gain | Little gain | **Do not adopt.** Salon's rate is already low |
| Active voice (3.6) | Fits: the actor matters | Fits: an agent must know whether it, salon or the person acts | Fits | **Adopt** in documents and texts: name the actor unless the actor is unknown or does not matter |
| Short sentences: 20 words for an instruction, 25 for a description (4.1, 5.1, 6) | Fits | Fits strongly for instructions | Fits for step lines and summaries | **Adopt as a limit with an exception**: a sentence over the limit becomes a list or two sentences |
| Do not omit words (4.2) | Fits: gapping makes the reader rebuild the verb | Fits | Fits | **Adopt**, for documents and agents' texts. The page's fragments are not affected |
| Vertical lists for complex text (4.3) | Fits | Fits: each item can be checked | Fits: a reviewer checks one condition at a time | **Adopt** |
| One instruction per sentence (5.2) | Fits in the manual's procedures | Fits strongly | Fits for briefs | **Adopt** for agents' texts and briefs |
| Imperative, condition first (5.3, 5.4) | Fits | Already mostly met | Fits for briefs | **Adopt**, mostly a statement of what is done now |
| Notes give information, not instructions (5.5) | Fits | Fits: an instruction hidden in a note may be missed | | **Adopt in part**: in a text for an agent, an instruction is not hidden in a description |
| One topic per paragraph, six sentences at most (6) | Fits for the concepts | Fits | Fits | **Adopt** |
| Safety-instruction shape (7) | Already met by refusals | | | **Already met**: refusals give the condition and the way |
| No semicolons (8.1) | Mild gain in documents | Fits: a semicolon often joins two instructions | Fits | **Adopt** for agents' texts and plan steps; advise in documents |
| No phrasal verbs (9.3) | Mixed: salon's plain style uses them on purpose | Fits where the verb carries a technical meaning | Fits | **Adopt in part**: no phrasal verb for a technical act; use the term ("merge", "escalate") |

## 6. Recommendations for language.md

Ranked by value. Each gives proposed wording, an example from salon's text, and whether it can
be checked by a program. Part 2 of language.md now has five rules for the documents and none
for text salon tells its agents. I propose that part 2 covers both, or that a part 3 is added
for the agents' texts. The wording below assumes part 2, "The documents and the agents'
texts".

### 1. One word, one meaning (highest value)

Proposed wording:

> **A word that is a term means that term and nothing else.** A term is a word in the Terms
> table or a concept in `docs/salon/concepts/`. Where a term's word is wanted in another
> sense, use another word. "Hold" is the state "held by a gate"; for the other senses write
> "contains", "is true", "keeps … from starting", "checks against". The same thing has the
> same name in every text: "the person" in what salon tells its agents, not "the user" in some
> and "the person" in others.
>
> **A technical act is named by its term, not by a phrasal verb.** "Merge", not "take in";
> "escalate", not "go up". Terms that are phrasal verbs, such as "Send back", stay.

Before (`Texts/review-plan.md`): "What the plan says the code does now holds. Read the code
for each such claim".
After: "What the plan says the code does now is true. Read the code for each such claim".

Before (`Texts/step-conflict.md`): "Your worktree holds the merge of that branch into your
work, begun."
After: "Your worktree contains the merge of that branch into your work. Salon has begun the
merge and not finished it."

Before (`concepts/SAL-CN-10-gate.md`): "Once every task of the plan has ended, the plan's
branch takes in the repository's branch if that has moved".
After: "Once every task of the plan has ended, salon merges the repository's branch into the
plan's branch if the repository's branch has moved."

Before (`src/Salon.Engine/ArchivedTasks.cs`): "cannot be understood. Mend it or delete it."
After: "cannot be understood. Correct the file or delete it."

The Terms table would also gain the documents' own terms with their meaning: landing,
stretch, territory, after, owner, mend. Where one of these has a concept, the table cites it.

Mechanical check: partly.

- "The person" against "the user" in `src/Salon.Core/Texts/*.md`: a first-tier test beside
  `tests/Salon.Core.Tests/TextsTests.cs` fails on "the user" in any template. Easy.
- Reserved words: a test lists, for each template, each use of a reserved word ("hold",
  "held", "land", "take in", "mend") with its sentence. It cannot tell the sense. It can fail
  on the phrasal verbs that have a term ("take in", "go up"), and print the rest for review.
  For the documents the same list is an advisory report, not a failing test.
- "Verify" in text shown to the person: a test over the validator's messages. Easy.

### 2. Sentence length, with lists as the remedy

Proposed wording:

> **An instruction is at most 20 words; a sentence that describes is at most 25.** Code spans
> and addresses count as one word. A sentence that cannot be cut to the limit becomes a list,
> or two sentences. In plan steps, the limit is for each sentence, not for the step.
>
> **A series of conditions, or more than three things of one kind, is a list**, one to a line.

Before (`concepts/SAL-CN-2-task.md`, 56 words): quoted in section 4.
After:

> Salon does not begin a merge in these cases, and the task shows "Not merged" with the reason:
>
> - the merge would conflict;
> - the merge would overwrite changes in the working tree;
> - the checkout has a merge, rebase, pick or revert of its own under way.
>
> The task then waits. Merge it with `salon merge` or the page's Merge. Or merge the branch by
> hand and run `salon merge` to tell salon.

Before (SAL-PL-24, "What is there already"): the `Ready` sentence quoted in section 4.
After:

> Otherwise `Ready` returns each unticked step or part that meets all of these conditions:
>
> - salon is to do the step;
> - the step is not a gate and not a `plan` step;
> - the step has no parts;
> - the step was approved;
> - no waiting change touches the step;
> - no task has begun on the step;
> - the step's afters are met.

Mechanical check: yes. A first-tier test splits each template in `src/Salon.Core/Texts/` into
sentences and fails on one over 25 words, naming the file and the sentence. The test must
ignore placeholders and code spans as the count does. For the documents, the same count
runs as an advisory report: sentences over 25 and over 40 words, by file. `salon plan check`
could warn on a plan step's sentence over 40 words, but should not refuse: a plan is refused
only for what makes it wrong. The script used for section 4 shows the count is cheap.

### 3. Leave no word out

Proposed wording:

> **Write each sentence in full.** Do not leave out a verb that an earlier part of the
> sentence gave: "`settle` is the seconds…", not "`settle` the seconds…". Where many names
> each need a meaning, use a list of the names.

Before (`manual/workflows.md`): "`{home}` is an empty folder made for the call, `settle` the
seconds a page is given before its picture, `browser` the browser's executable where salon is
not to look for one, and `claims` what a call claims of the machine."
After:

> - `{home}` is an empty folder that salon makes for the call.
> - `settle` is the number of seconds that salon waits before it takes a picture of a page.
> - `browser` is the browser's executable, where salon is not to find one itself.
> - `claims` is what a call claims of the machine.

Before (`Texts/questions.md`): "Give `question` the question, `background` what they need to
answer it, and `blocks` which part of the plan waits on the answer."
After: "Give `question` the question. Give `background` what the person needs to answer it.
Give `blocks` the part of the plan that waits on the answer."

Mechanical check: partly. A pattern of a comma, a code span, then an article or "what"
(`, \`[^\`]+\` (the|a|what)`) finds most of salon's cases. It will have false finds, so it
belongs in the advisory report, and a reviewer decides.

### 4. One instruction to a sentence, in text for agents

Proposed wording:

> **In text salon tells an agent, give one instruction in each sentence.** Put the condition
> first: "Where …, do …". Do not join two instructions with a semicolon or with "and". Do not
> put an instruction inside a sentence that describes.

Before (`Texts/questions.md`): "Elevate an option by its letter only when you have enough of
the picture to choose, and say why; where you have not, ask instead."
After: "Where you know enough to choose, elevate an option by its letter. Say why you chose it.
Where you do not know enough, ask the person instead."

Before (`Texts/report-friction.md`): "Most steps have nothing of the kind: then do not call it,
and do not say that there was nothing."
After: "Most steps have nothing of the kind. Then do not call `report_friction`. Do not say
that there was nothing."

Mechanical check: in part. A test fails on a semicolon in a template (there are few, about 2
per thousand words). Counting instructions in a sentence needs a parser, so that half goes to
review, or to the evals below.

### 5. Name who acts

Proposed wording:

> **Name who acts: the person, salon, the owner, the Desk or the agent.** Use the passive only
> where who acts is unknown or does not matter.

Before (`concepts/SAL-CN-10-gate.md`): "When they pass the landing is recorded in the plan's
log as shown, and when one fails none is and it is an escalation about the branch, which holds
the plan only at that gate".
After: "When the checks pass, salon records in the plan's log that the landing is shown. When
a check fails, salon records no landing. Salon escalates the failure as an escalation about
the branch. The escalation keeps the plan at that gate only."

Mechanical check: an advisory count only. A pattern for a form of "be" and a past participle
finds most passives and some adjectives. Report the share by file, and flag a concept or
template that is over half passive.

### 6. No inverted conditions

Proposed wording:

> **A condition begins with "if", "where" or "when".** Not "were no gate reached", "had the
> branch no …" or "should it fail".

Before (SAL-PL-24a): "each step or part that `Ready` would return were no gate reached and had
the plan's branch no `Owed`, `TookInEscalation`, `TaskEscalation` or `Conflict`."
After: "each step or part that `Ready` would return if no gate were reached and if the plan's
branch had none of `Owed`, `TookInEscalation`, `TaskEscalation` and `Conflict`."

Mechanical check: yes, nearly exact. A sentence-initial or comma-led "were", "had" or "should"
followed by a subject is found by a short pattern. Fail in templates; report in documents and
plans.

### 7. Extend the pronoun rule from plan steps to all agent texts and briefs

Proposed wording:

> **A sentence names what it is about.** In plan steps, briefs and text salon tells its agents,
> do not use "it", "this", "that" or "the above" for something another sentence said. Name a
> plan step by its full address, such as `SAL-PL-24a`, never as "step a of SAL-PL-24".

Before (`manual/workflows.md`): "That is so of a task of no plan: in a task of an approved plan
the author writes the plan's territory instead".
After: "A task of no plan is offered the same. In a task of an approved plan, the author writes
the plan's territory instead".

Before (the Desk's brief in `docs/salon/tasks/20261210-1219-reviewed/summary.md`): "Build step a
of plan SAL-PL-24."
After: "Build SAL-PL-24a."

Mechanical check: yes for two parts. A sentence that starts "It", "This" or "That" and a verb is
found by a pattern; report it. "step <letter> of (plan )?SAL-PL-" is found exactly; the Desk's
text that writes briefs can be tested for it, and a plan check can refuse it in a step line.

### 8. One topic to a paragraph

Proposed wording:

> **A paragraph has one topic and at most six sentences.** In a concept, each rule that a
> person could cite on its own is a paragraph of its own.

Before: the first paragraph of "Rules" in `concepts/SAL-CN-10-gate.md`, seven sentences and about 200 words.
After: four paragraphs, on when a gate is reached, the landing's checks, when a gate is
withdrawn, and checks for landings only.

Mechanical check: yes. Count sentences in each paragraph of the concepts and manual. Report
paragraphs over six.

### What the rules would not change

- **The page.** Part 1 of language.md is already stricter than STE for labels, buttons and
  states. STE adds nothing there except the one-meaning rule.
- **British spelling, the Terms table, quoting the person with the date.** STE has no
  equivalent of the last; it should stay.
- **"-ing" forms, the present perfect, modals.** Salon uses few, and they carry meaning.

## 7. How to know it helped

Salon can test the agents' half of this itself. `src/Salon.Eval/` has cases for the author,
the reviewer, the owner and the Desk, and `tests/Salon.Core.Tests/TextMarksTests.cs` shows that
a changed template changes its mark, so a result can be tied to the text that gave it.

1. Rewrite one template by recommendations 1 to 4, for example `Texts/review-plan.md` or
   `Texts/questions.md`.
2. Run the cases that use the template against the baseline, at the same model.
3. Keep the rewrite where it is no worse and shorter, or better. Drop it where it is worse.

This is the only way to show that STE-style text changes what salon's agents do. The public
evidence does not show it. Evals spend money, so this is a `spends` step in a plan, and the
person decides it.

The rules for the person's documents are best judged by the person reading one rewritten
concept, such as `SAL-CN-10-gate.md`, beside the current one.

## 8. Claims I could not check

- **The exact Issue 9 wording and numbering of each rule.** I did not have the standard. Rule
  numbers in section 2 come from a checker's list for Issue 8. Sources agree that Issue 9 added
  no rules and reworded 31.
- **The count of rules.** Wikipedia and tcworld say 53. One search summary said 65. I used 53.
- **The size of the dictionary.** Sources say about 900, or 875.
- **The 20 and 25 word limits in Issue 9.** Every secondary source gives them. None quoted
  Issue 9's text.
- **The six-sentence paragraph limit.** From Wikipedia only.
- **The authors of the 1995 study.** One review names "Shubert et al., 1995". I could not
  confirm this against the article.
- **ASD's AI white paper.** I read only its public page, not the paper itself.
- **The SimpleEnglish skill's figures.** They are the project's own, judged by models of the
  same family. I did not run them.
- **ASD's own FAQ** (asd-ste100.org) refused the request (HTTP 403). The FAQ quote is from
  Wikipedia.

## Sources

- [wiki]: Wikipedia, "Simplified Technical English". https://en.wikipedia.org/wiki/Simplified_Technical_English
- [asd9]: ASD, "Simplified Technical English ASD-STE100 Issue 9". https://asd-europe.org/news-media/news-events/news/simplified-technical-english-asd-ste100-issue-9
- [tcw]: tcworld, "ASD-STE100 Issue 9: Setting a standard for technical documentation". https://www.tcworld.info/e-magazine/column/asd-ste100-issue-9-setting-a-standard-for-technical-documentation
- [asdai]: ASD, "White paper: ASD-STE100 and artificial intelligence". https://www.asd-europe.org/news-media/news-events/news/white-paper-asd-ste100-and-artificial-intelligence/
- [se8]: TechScribe term checker, "Term checker rules for ASD-STE100 issue 8". https://simplified-english.co.uk/rules-ste8.html
- [ts]: TechScribe, "ASD-STE100 Simplified Technical English". https://techscribe.co.uk/techw/asd-simplified-technical-english.htm
- [irbw]: I'd Rather Be Writing, "HyperSTE, Simplified Technical English, ASD-STE100" (2017). https://idratherbewriting.com/2017/01/25/hyperste-simplified-technical-english-asd-ste100/
- [ubc]: UBC Library, thesis record on Simplified English and non-native technicians (1998). https://open.library.ubc.ca/collections/831/items/1.0078187
- [jtwc]: Catalogue record of the 1995 *Journal of Technical Writing and Communication* article. https://katalog.adlr.link/Record/ai-49-aHR0cDovL2R4LmRvaS5vcmcvMTAuMjE5MC93ZzY5LWQ3NGItNGRsbC0yd2Jr?lng=en
- [saab]: A. Nieminen, "Expert in the Loop: LLM Assistance for Technical Documentation Writing. Case Study at Saab AB", master's thesis, University of Gothenburg, 2025. https://gupea.ub.gu.se/server/api/core/bitstreams/99118e8e-c4b5-4571-bd7a-3c1126fa6418/content
- [se]: SimpleEnglish agent skill, README. https://raw.githubusercontent.com/AminBlg/SimpleEnglish/main/README.md
- [menon]: P. G. Menon, "Prompting in Simplified Technical English: Borrowing ASD-STE100 for LLM Output", 2026-10-08. https://themenonlab.blog/blog/asd-ste100-simplified-technical-english-prompting
- [speciale]: SpeciaLex, Findings of EMNLP 2024. https://aclanthology.org/2024.findings-emnlp.52.pdf
- [goog]: Google, Technical Writing One, "Short sentences". https://developers.google.com/tech-writing/one/short-sentences
- D. Zambrini and O. Chiarello, "Lexical Management in a Controlled Dictionary: A Diachronic Study of ASD-STE100 Entries for Letters A–C", MDTT 2026, CEUR-WS vol. 4219. Most dictionary entries (about 75%) change little between issues. https://ceur-ws.org/Vol-4219/paper4.pdf

[wiki]: https://en.wikipedia.org/wiki/Simplified_Technical_English
[asd9]: https://asd-europe.org/news-media/news-events/news/simplified-technical-english-asd-ste100-issue-9
[tcw]: https://www.tcworld.info/e-magazine/column/asd-ste100-issue-9-setting-a-standard-for-technical-documentation
[asdai]: https://www.asd-europe.org/news-media/news-events/news/white-paper-asd-ste100-and-artificial-intelligence/
[se8]: https://simplified-english.co.uk/rules-ste8.html
[ts]: https://techscribe.co.uk/techw/asd-simplified-technical-english.htm
[irbw]: https://idratherbewriting.com/2017/01/25/hyperste-simplified-technical-english-asd-ste100/
[ubc]: https://open.library.ubc.ca/collections/831/items/1.0078187
[jtwc]: https://katalog.adlr.link/Record/ai-49-aHR0cDovL2R4LmRvaS5vcmcvMTAuMjE5MC93ZzY5LWQ3NGItNGRsbC0yd2Jr?lng=en
[saab]: https://gupea.ub.gu.se/server/api/core/bitstreams/99118e8e-c4b5-4571-bd7a-3c1126fa6418/content
[se]: https://raw.githubusercontent.com/AminBlg/SimpleEnglish/main/README.md
[menon]: https://themenonlab.blog/blog/asd-ste100-simplified-technical-english-prompting
[speciale]: https://aclanthology.org/2024.findings-emnlp.52.pdf
[goog]: https://developers.google.com/tech-writing/one/short-sentences
