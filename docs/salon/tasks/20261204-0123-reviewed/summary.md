---
task: 20261204-0123-reviewed
address: SAL-TK-143
workflow: reviewed
steps: SAL-PL-14a
stopped: reviewed
started: 2026-12-03T14:23:55Z
ended: 2026-12-03T14:45:18Z
branch: sal/tk-143
base: e68b2fa25fa6c21f948aad3fdb7a664f06218b12
tokens: 151019
budget: 0
---

# Task 20261204-0123-reviewed

## Task

> You are building step a of plan SAL-PL-14, `docs/salon/plans/SAL-PL-14-answered-choices-recorded-by-code.md`. Read that document first, above all "What is there already", "The author's choices" and "The words". The step's line, added with this brief, is what is to be built; the notes below help you build it and ask for nothing beyond it.
>
> Why: a person's reply to a planner's question is recorded in the task's log and not in the plan's document. This step gives questions a form in a plan, as pure code in `Salon.Core` (no I/O). Later steps use it: the `plans` check and approval (b), and `Driver`, which commits moved entries (c). So make the public surface usable by them: reading entries (task address, number, section), moving an entry for a thread, and the refusals of a document against a task's threads. Do not wire any of it in. Add only new files: `src/Salon.Core/PlanQuestions.cs` and tests in `tests/Salon.Core.Tests/`.
>
> Where to look:
> - `src/Salon.Core/Questions.cs`: `QuestionThread` (`Number`, `Open`, `Replies`, `Withdrawn`, `Taken`), `ForkOption`, `Questions.Blocks`. A choice "the plan was written on" is a `ChoicesOffered` with `ProceedsMeanwhile`; its elevated option is `Elevated`.
> - `src/Salon.Core/Events.cs`: `QuestionPut`, `QuestionAsked`, `ChoicesOffered`, `QuestionReplied` (`Text`, `Option`, `By`, `At`), `QuestionWithdrawn`. A question's number is the put event's `Seq`.
> - `src/Salon.Core/Plans.cs`: `Read` and `WithTerritory` show how fenced blocks are recognised (follow the same rules for opening and closing), and how a document is edited line by line while `\r\n` endings are kept. You may not edit this file; `Plans` is a partial class, but what you need belongs in your new file.
> - `src/Salon.Core/PromptBuilder.cs` (`Date`) shows how a date is already written from an event: `yyyy-MM-dd`, invariant culture.
>
> The form (the exact words are under "The words" in the plan; use them literally):
> - An entry is a list item headed `- **Choice N of SAL-TK-n: <title>.** ...` or `- **Question N of SAL-TK-n: <title>.** ...`, in the sections `## Decided`, `## The author's choices` or `## Open`, running over the indented lines beneath it. Planners wrap at about 100 columns, the heading included, so a heading may break over lines (see the entries under "Open" in the plan's own document), and `Written on option a.` may be broken too. A title may itself contain full stops or other punctuation; be tolerant of that. Entries are keyed by both the task and the number: an entry of another task with the same number is not this thread's.
> - The option letter is the thread's elevated one; `a` in the plan's examples is only the example.
> - A label or "leads to" text from the log may contain newlines (up to 2000 characters); what is written must still read back as one entry.
> - Real documents may lack a section you move into, or have an "Open" that holds other prose or older entries not in this form (look through `docs/salon/plans/`). Leave all other text as it is. "Open" reads "Nothing." only when the move leaves it with no entry and no other text.
>
> Tests cover: each move (to "Decided" for a bare first reply taking the elevated option; to "The author's choices" for a withdrawal); each case left unchanged (any other reply, such as another option, the elevated option with words, words alone, a question or a blocking choice, an unanswered thread, and "Open" with no entry for the thread saying the elevated option's letter); each of the four refusals, each naming the question and giving the line to write; line endings kept; and an entry inside a fenced block not read.
>
> Done when the new tests and the existing ones pass and the build is clean.
>
> The step's line, as the user approved it: **Questions have a form in a plan.** A new file in `Salon.Core`, `PlanQuestions.cs`, reads the entries headed as under "The words" in the "Decided", "The author's choices" and "Open" sections of a plan's document, each entry running over the indented lines beneath its first and none read inside a fenced block. SAL-PL-14a defines there a function that, given a document, a task's address and a `QuestionThread`, gives the document with the thread's entry moved from "Open": to "Decided" for a first reply that takes the elevated option of a `ChoicesOffered` with `ProceedsMeanwhile` and has no words, and to "The author's choices" for such a choice withdrawn. The moved entry is written as under "The words", with the title kept, the label and what it leads to from the log, and the person and date from the event. An "Open" left with no entry and no other text reads "Nothing.". The document is given back unchanged for any other reply, and where "Open" has no entry for the thread that says the elevated option's letter. SAL-PL-14a also defines there the refusals of a document against a task's threads: an answered question with an entry under "Open"; an answered question with no entry under "Decided"; a withdrawn choice the plan was written on with an entry under "Open"; and an unanswered, unwithdrawn choice the plan was written on with no entry under "Open" saying the elevated option. Each refusal names the question and gives the line to write. Changes only new files in `src/Salon.Core/` and `tests/Salon.Core.Tests/`. Tests cover each move, each case left unchanged, each refusal, line endings kept, and an entry inside a fenced block.
>
> This is step SAL-PL-14a of the plan in docs/salon/plans/SAL-PL-14-answered-choices-recorded-by-code.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step SAL-PL-14a and ticked it in the plan. The build is clean and the 28 new tests pass. An earlier run that included `ArchitectureTests` and `TestTierTests` failed only on a wrong line wrap expected by one of my new tests, which I then corrected. I did not run the whole first tier, which salon's check runs next.  ## What was added Only two new files: `src/Salon.Core/PlanQuestions.cs` and `tests/Salon.Core.Tests/PlanQuestionsTests.cs`. Nothing is wired in, and there are no new packages or project references.  The public surface for steps b and c: - **`PlanQuestions.Read(text)`** returns each `QuestionEntry`: task address, number, section, title, the text after the heading, and its line range. `WrittenOn(letter)` and `Of(task, number)` test an entry. - **`PlanQuestions.Move(text, task, thread)`** returns the document with the entry moved, or unchanged. - **`PlanQuestions.Refusals(text, task, threads)`** returns the refusals as strings. An answered question still under "Open" and missing from "Decided" gets two.  ## Choices I made where the brief was silent - **Headings:** the title must end in `.`, `?` or `!` before the closing `**`. "Written on option x." must come straight after the heading. - **Entry extent:** an entry also covers indented paragraphs after a blank line, and indented fenced blocks that close within it, so a move leaves no orphaned text. - **Follow-ups:** a bare first reply still moves the entry even if a later follow-up in words exists. Step c has to send that follow-up back to the planner. - **"Nothing.":** if the target section holds only "Nothing.", the moved entry replaces it. - **Missing sections:** a missing "Decided" or "The author's choices" is created ahead of the sections that follow it. - **Wrapping:** written entries wrap at 100 columns. Text from the log is collapsed to single spaces, and no line is allowed to start like a fence, checkbox or list item. A line can therefore run slightly over. - **Lines to write in refusals:** the plan gives no wording for a reply with words, so I used `… Leads to: x. In words: "…"` for a choice, and `(person, date): "…"` where no option was taken. The title shows as `<title>` if the document has no entry to take it from. - **Missing name:** a reply with no name is attributed to "the person".  `PlanQuestions.cs` repeats the fence pattern and its open and close rule from `Plans`, because I was limited to new files and the pattern there is private. A later step that may edit `Plans.cs` could share it. | 107085 | daffa968 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defects found. `src/Salon.Core/PlanQuestions.cs` does what the step's line asks. `Read` reads entries in "Decided", "The author's choices" and "Open", each keyed by task and number. It joins an entry's indented lines before matching, so a heading or `Written on option x.` that breaks over lines is read. A title may hold full stops. Entries inside a fenced block are not read, by the same open and close rules as `Plans.Read`. - `Move` moves an entry to "Decided" only for a first reply that takes the elevated option of a `ProceedsMeanwhile` choice and has no words. It moves one to "The author's choices" only for such a choice withdrawn. It uses the elevated letter, not a fixed `a`, and needs an "Open" entry for that task and number saying that letter. In every other case it gives the document back unchanged. The written forms match "The words". Label and leads-to are put on one line and wrapped near 100 columns. A wrapped line never begins with a mark that would start a block of its own, so the entry reads back as one entry, and the test checks this against `Plans.Read`. A section the document lacks is made. "Nothing." is replaced in "Decided", and "Open" reads "Nothing." only when nothing else is left in it. Other text is kept, and so are `\r\n` endings and a missing final newline. - `Refusals` gives the four refusals the step names. Each names the question and gives the line to write. The withdrawn and unanswered cases apply only to choices with `ProceedsMeanwhile`. - The tests cover each move, each case left unchanged, each refusal, kept line endings and a fenced entry. Only new files were added, plus the tick of step a in the plan, which is built whole. `Salon.Core` stays free of I/O, and no references were added. - Not verified by me: the selected test run waited for machine resources (about 17 minutes in the queue), so I did not run it again. I relied on the workflow's checks: build passed and 6,435 tests passed, these new ones among them. | 43934 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,435 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/PlanQuestions.cs`
- `tests/Salon.Core.Tests/PlanQuestionsTests.cs`
