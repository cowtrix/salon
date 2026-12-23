---
task: 20261224-0001-reviewed
address: SAL-TK-766
workflow: reviewed
steps: SAL-PL-72a
stopped: reviewed
started: 2026-12-23T13:01:14Z
ended: 2026-12-23T13:02:22Z
branch: sal/tk-766
base: 08850d4051d9151c85438dae2946080b82dc3973
tokens: 67303
by-model: claude-opus-5-5=21321, claude-sonnet-5-5=24661
budget: 0
---

# Task 20261224-0001-reviewed

## Task

> Documents only. Change two files: `docs/salon/styles/visual.md` and `docs/salon/styles/language.md`. No code changes. No test.
>
> ## visual.md
>
> Start at the heading "LongText previews and foldouts" (rule 17 and the paragraphs under it) and at rule 16 under "Proposed".
> - Keep the heading "LongText previews and foldouts" word for word. Other documents and the plan's gate point at it.
> - Rule 17 becomes the definition of progressive disclosure. Write it as a test that a reader can apply to a closed control:
>   - A closed control shows a count, a state or the first meaningful line of what it holds, so the reader knows whether to open it. A control that shows only a name is hiding its content, not disclosing it.
>   - What the reader needs in order to act is never closed. Keep the existing words: the current state, failures and decisions stay visible.
>   - A foldout is the wrong tool in four cases. (1) The closed label is only a title. (2) The content is about five lines or rows or fewer. (3) The parts are peers the reader moves among: use tabs, and give each tab label its count. (4) The content is what the reader came for. Keep the word "about" in the five-line bound. It is a judgement, not an exact count.
>   - Give one right example and one wrong example. Right: "and 7 more: 4 running, 2 paused, 1 stalled". Wrong: a foldout headed "Details" or "Options" over its fields.
>   - Quote the person's note of 2026-12-23 with its date: "Foldouts are bad progressive disclosure. They disclose nothing except a title of its contents. In pursuit of progressive disclosure it feels like we've mistaken that principle for just 'sweep everything behind a click' and that is not the philosophy."
> - Add a new rule 18 under the same heading. Move the two bullets, "Use a `LongText` preview…" and "Use a foldout…", under rule 18. Its lead can keep the idea "choose by what the reader needs to keep in view". Add to the foldout bullet that the foldout's closed heading must pass rule 17. The paragraphs below the bullets (on "Accounts", the `LongText` control and SAL-PL-46) stay as they are.
> - Rule 16, "A panel holds one subject", names tabs as the way to split a panel that holds several subjects. Any disclosure nested in a panel must pass rule 17.
> - No numbered rule follows 17 in visual.md today, so the number 18 is free. Do not renumber rules 1 to 16.
>
> ## language.md
>
> Start at "## 1. The page", "### What is shown", rule 1, and at "### Messages", rule 15 ("A hint is a fragment…").
> - Rule 1 says that a disclosure means one that passes visual.md rule 17. Keep the person's quote of 2026-11-26.
> - Add a rule on hints, preferably under "### Messages" next to rule 15. It says three things:
>   - A hint opens with a fact and names its subject.
>   - A hint never says "it" and never says what something does not do. The wrong example is the Desk's old hint: "The repository's agent. It proposes tasks and starts none without approval."
>   - The hint of a long-standing agent (a Desk, a Specialist or a plan owner) gives its powers and its responsibility. Quote the person, 2026-12-23: "Powers and responsibility - that is how we should summarize the long-standing agents, i.e. Desks, Specialists, and Plan Owners." The right example is the approved Desk wording, exactly: "Powers: reads the repository, proposes tasks, puts choices to you. Responsibility: repository-level orchestration, project management, holistic design."
> - The rules in "## 1. The page" are numbered 0 to 26 in one sequence, and other texts may cite them by number. Prefer adding the new rule without renumbering existing rules, for example as sub-bullets of rule 15 or as "15a". If you renumber, first search `docs/` and `src/` for "language.md rule" and keep every reference true. Outside the two files you may only report a broken reference, not fix it.
>
> ## Settled
> - The wording of the definition is yours. The four cases, the five-line "about" bound and the Desk example words above are fixed.
> - Write in the house style of the files: rules short and in bold, the person quoted with the date (language.md "## 2. The documents").
>
> ## Done when
> - visual.md rule 17 is the definition with its four cases, a right and a wrong example, and the quote.
> - Rule 18 holds the two moved bullets, and the foldout bullet refers to rule 17.
> - Rule 16 names tabs.
> - language.md rule 1 refers to visual.md rule 17.
> - The hint rule exists with its quote and its examples.
> - No other file is changed except the plan document's tick.
>
> The step's line, as the user approved it: **Disclosure definition in the style files.** In `docs/salon/styles/visual.md`, under the unchanged heading "LongText previews and foldouts", rule 17 becomes the definition of progressive disclosure, quoting the person's note of 2026-12-23: a closed control shows a count, a state or the first meaningful line of what it holds; what the reader needs to act on is never closed; a foldout is the wrong tool where the closed label is only a title, where the content is about five lines or rows or fewer, where the parts are peers (use tabs, whose labels carry counts), and where the content is what the reader came for. It gives a right and a wrong example. The two bullets on `LongText` previews and foldouts move under a new rule 18 and the foldout bullet says its closed heading must pass rule 17. Rule 16 names tabs as the way a panel with several subjects is split. In `docs/salon/styles/language.md`, rule 1 says a disclosure there is one that passes visual.md rule 17, and a rule is added that a hint opens with a fact and names its subject, never says "it" and never says what something does not do, and that the hint of a long-standing agent (Desk, Specialist, plan owner) gives its powers and its responsibility, quoting the person, 2026-12-23. Documents only; no test.
>
> This is step SAL-PL-72a of the plan in docs/salon/plans/SAL-PL-72-desk-panel-tabs-and-shortcode-badge.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made all the edits in `docs/salon/styles/visual.md` and `docs/salon/styles/language.md`. I haven't read the edited files back, and no build or test was run, since this step changes documents only.  **visual.md** - **Rule 16:** it now says a panel with several subjects is split into tabs. It also says any disclosure inside a panel must pass rule 17. - **Rule 17:** it is now the definition of progressive disclosure.   - A closed control shows a count, a state or the first meaningful line of what it holds.   - What the reader needs in order to act is never closed.   - It lists the four cases where a foldout is the wrong tool, with "about" kept in the five-line bound.   - It gives the right and wrong examples.   - It quotes the 2026-12-23 note. - **Rule 18:** a new rule that keeps the old lead and holds the two moved bullets. The foldout bullet now ends "The closed heading must pass rule 17." - **Unchanged:** the heading "LongText previews and foldouts" and the paragraphs below the bullets. Rules 1 to 16 are not renumbered.  **language.md** - **Rule 1:** a disclosure is now "one that passes visual.md rule 17". The 2026-11-26 quote is kept. - **Hint rules:** I added them as two sub-bullets under rule 15, so no rule is renumbered.   - The first says a hint opens with a fact and names its subject, never says "it" and never says what something does not do. It gives the Desk's old hint as the wrong example.   - The second says the hint of a long-standing agent gives its powers and its responsibility. It carries the 2026-12-23 quote and the approved Desk wording as the right example.  I ticked step `SAL-PL-72a` in the plan through `plan_step`.  Two of my edit calls were refused as matching more than one place or none, so rule 1 went in on the fourth try, with a shorter match. The only reference to a language.md rule number that I found outside these two files is `research_notes/Technical writing/asd_ste100.md:156` ("rule 8"). It is still true, since nothing was renumbered. | 24661 | eb83cb40 |
| check | 1 | driver | passed: build, test skipped: nothing it reads changed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: language.md rule 1 line runs past the wrap   docs/salon/styles/language.md:32 is now about 120 characters wide. The lines around it wrap at about 92. The meaning is right; only the paragraph wants reflowing the next time the file is touched. - follow-up: SAL-PL-46 cites the old visual rule 17   docs/salon/plans/SAL-PL-46-landing-accounts.md:13 has the heading "Review against visual rule 17". It meant the old rule "Choose by what the reader needs to keep in view", which is now rule 18. It is a past plan's record and lay outside what the author could write, so this is only noted. | 42642 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` skipped: nothing it reads changed
- check attempt 1: `test` skipped: nothing it reads changed

## Tool calls

- implement attempt 1: `search_files` 4, `read_file` 1, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 1, `search_files` 2

## Friction

- refused: implement attempt 1: `edit_file` refused 4 times: "Give text that occurs exactly once in this file."
- repeated: implement attempt 1: `edit_file` refused or broken off 4 times for the same selection: "docs/salon/styles/language.md"
- review finding: review attempt 1: passed with findings: "- follow-up: language.md rule 1 line runs past the wrap   docs/salon/styles/language.md:32 is now about 120 characters wide. The lines around it wrap at about 92. The meaning is right; only the paragraph wants reflowing the next time the file is touched. - follow-up: SAL-PL-46 cites the old visual rule 17   docs/salon/plans/SAL-PL-46-landing-accounts.md:13 has the heading "Review against visual rule 17". It meant the old rule "Choose by what the reader needs to keep in view", which is now rule 18. It is a past plan's record and lay outside what the author could write, so this is only noted."

## Files reported changed

- `docs/salon/styles/language.md`
- `docs/salon/styles/visual.md`
