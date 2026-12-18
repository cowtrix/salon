---
task: 20261218-1625-reviewed
address: SAL-TK-551
workflow: reviewed
steps: SAL-PL-49d
stopped: reviewed
started: 2026-12-18T05:25:13Z
ended: 2026-12-18T05:40:27Z
branch: sal/tk-551
base: f481a6718ec6a2d367184c17e5f35effda587ba5
tokens: 424099
by-model: claude-opus-5-5=80644, claude-sonnet-5-5=262811
budget: 0
---

# Task 20261218-1625-reviewed

## Task

> Wanted: the incidents recorded in `docs/salon/design.md` drafted as friction summaries, `reports/frictions/<yyyymmdd-hhmm>-<slug>/summary.md`, one for each day or session in which an incident arose. design.md will later be cut to a short map, so an incident or a detail you leave out is lost. The person will move your folders to `docs/salon/tasks/` and commit them. A later step reads them there and checks each proposal against the code.
>
> The person, 2026-12-18, on frictions: they are "the responsibility of the summary document". The request adds: they go in the Friction section of the summary of the work they arose in, for work done by hand at `docs/salon/tasks/<yyyymmdd-hhmm>-<slug>/summary.md`, and "The fix is tracked by a plan step or a task."
>
> What counts as an incident
> - Every `### Observed:` section. Most are in section 14 ("## 14. Dogfooding", from about line 2708). Search for them rather than trusting a count.
> - Any section or passage elsewhere in the file, under another heading or none, that tells an incident with a proposal. Read the whole file for these; section 14's own prose beside the "Observed" sections is worth checking too.
>
> What each entry keeps, under the summary's `## Friction` heading
> - What happened.
> - The person's quoted words, exactly, with their dates.
> - The proposal.
> - Any "Built" or "Decided" line, with the plan or step address it cites.
> An entry carries the content over rather than shortening it to a line. It must read on its own, outside design.md: where the text says "section 15" or "the widgets of section 3", say what is meant, or cite a heading that will still make sense.
>
> The summary files
> - Follow the shape of the hand-written summaries, for example `docs/salon/tasks/20261128-2000-wording-pass/summary.md`: front matter, a title, then sections. Invent no facts for fields you cannot establish (shape, checks, what was built); leave them out, and say in the front matter that the summary was drafted later from design.md.
> - `docs/salon/tasks/` already holds hundreds of folders. A draft folder's name must not be the name of one of them, or moving it would overwrite that summary. Check each name. Where a summary for the session an incident arose in already exists there, you still write a new folder of your own, and name the existing summary in it.
> - Where design.md gives only a date, pick a time and say in the file that the time is not known.
>
> Leave `docs/salon/design.md` and everything under `docs/salon/tasks/` unchanged. Follow `docs/salon/styles/language.md` for your own words; British spelling.
>
> Done when
> - Every incident of design.md is under the `## Friction` heading of exactly one summary under `reports/frictions/`.
> - Your account lists each incident (its heading or line) with the summary that holds it, so that a reviewer can count them against design.md.
>
> The step's line, as the user approved it: **Draft the friction summaries.** The step writes `reports/frictions/<yyyymmdd-hhmm>-<slug>/summary.md`, one for each day or session in which an incident of `docs/salon/design.md` arose. Every "### Observed:" section, and any section elsewhere in the file that tells an incident with a proposal, is under the `## Friction` heading of one of those summaries. Each entry keeps what happened, the person's quoted words with their dates, the proposal, and any "Built" or "Decided" line. A reviewer counts the incidents of `design.md` against the entries.
>
> This is step SAL-PL-49d of the plan in docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-49d` is done and ticked: the incidents in `docs/salon/design.md` are drafted as eight friction summaries, one per day, under `reports/frictions/`. I left `design.md` and `docs/salon/tasks/` unchanged. This is a docs-only change, so I ran no build or tests.  After writing the drafts, I compared them with the parts of `design.md` that hold the incidents, including the quoted words. I added one quotation that was missing, from 2026-11-26.  **Where each incident is**  Folders are `reports/frictions/<date>-1200-design-frictions/summary.md`. "Observed" means the entry has its own `### Observed:` heading in section 14; all 17 are listed.  \| Folder date \| Incident (heading or passage in `design.md`) \| Source \| \|---\|---\|---\| \| 20261125 \| Open questions arrive as a block \| Observed \| \| 20261125 \| A juncture is not an open question \| Observed \| \| 20261125 \| Running work was stopped by a slip \| Observed \| \| 20261126 \| A waiting task could not be acted on \| Section 3, task names and intervening \| \| 20261126 \| A click on the canvas lost the selection \| Section 3, bar and archive \| \| 20261127 \| The page had two chats \| Section 3, bar and archive \| \| 20261127 \| A step that could not do its work passed \| Section 3, `cannot_do` \| \| 20261127 \| A Desk could not open a task it had dispatched \| Section 3, archived tasks \| \| 20261128 \| Two authors ran one after the other (SAL-TK-22) \| Section 9, Swarms \| \| 20261215 \| A finished plan waits on a command \| Observed \| \| 20261216 \| A gate's work is out of sight \| Observed \| \| 20261216 \| An approved landing stood still \| Observed \| \| 20261216 \| A pending item at the bottom was easy to miss \| Section 3, conversation widgets \| \| 20261216 \| A title and its address were drawn twice \| Section 3, SAL-PL-40d \| \| 20261216 \| Task facts and one control took the inspector's room \| Section 3, SAL-PL-40f \| \| 20261216 \| A plan's move was answered in one large message \| Section 3, SAL-PL-40g \| \| 20261217 \| A territory change came after its step \| Observed \| \| 20261217 \| A Specialist was defined by its first job \| Observed \| \| 20261217 \| A fixed build did not reach its task \| Observed \| \| 20261217 \| A definition's name and file name differed only in case \| Section 3, Specialist definitions \| \| 20261217 \| A Specialist definition started without approval \| Section 3, Specialist definitions \| \| 20261217 \| Migration's first turn \| Observed \| \| 20261217 \| A Specialist's questions came as a numbered list \| Observed \| \| 20261217 \| A Specialist filled pages before it shaped them (also holds section 3's SAL-TK-536 line) \| Observed and section 3 \| \| 20261217 \| The list opened on the oldest finished plans \| Section 3, SAL-PL-41c \| \| 20261217 \| The list undid the reader's folding \| Section 3, SAL-PL-41d \| \| 20261217 \| The sidebar filled half of a phone's screen \| Section 3, SAL-PL-43a \| \| 20261218 \| A search warned of files it would never have shown \| Observed \| \| 20261218 \| A task was given an address it could not look up \| Observed \| \| 20261218 \| A waiting Specialist showed nothing on the plane \| Second half of that same Observed section \| \| 20261218 \| One answer settled two questions \| Observed \| \| 20261218 \| A Specialist ran on the cheapest model \| Observed \| \| 20261218 \| A Specialist held for a brief that had already landed \| Observed \|  **Left out on purpose**, so a reviewer can disagree: - stories about other products; - "Found 2026-11-29: a write outside the worktree is not seen", which was found by reading and caused nothing; - preferences about how the page looks, where nothing had got in the way; - the 2026-12-14 remark about large paragraphs; - design decisions that happen to quote the person.  **Not verified** - The 1200 in the folder names is a placeholder. Each file's front matter says the time is not known. - Which existing task summary belongs to an incident is partly inferred, and some incidents name none. - The "Built" and "Decided" lines are carried over from `design.md` and not checked against the code; a later step does that. | 262811 | e9fd93dd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: All 17 Observed sections are drafted, faithfully   I searched design.md for `### Observed`: 17 headings, lines 2756 to 3160. Each one is an entry under `## Friction` in exactly one draft (20261125, 20261215, 20261216, 20261217, 20261218). The second half of "a task was given an address it could not look up" became its own entry: the person's 2026-12-18 words on the plane showing nothing pending, plus its proposal. I compared the entries with section 14 line by line. What happened, the person's dated quotations, the proposals, and the Built/Decided lines (SAL-PL-47i, SAL-PL-47d, SAL-TK-536, SAL-TK-543) are carried over whole. Cross-references such as "section 15" and "section 3's widgets" are rewritten so the entries read on their own. - note: Incidents from other sections are included   From section 3: task names and intervening; the canvas click; the two chats; cannot_do; the archived task a Desk could not open; the pending item at the bottom; SAL-PL-40d/f/g; Specialist definitions (case of the name, approval); SAL-TK-536; SAL-PL-41c/41d/43a. From section 9: SAL-TK-22 and swarms. I checked the quotations against design.md lines 413, 614, 625, 803, 1908-1912, and the bar and archive passage. The 2026-11-26 and 2026-11-27 entries give the change's date as the date of the person's words. That is all design.md gives, and the summary says so. - note: Exclusions are a judgement, and they are disclosed   The author left out: "Found 2026-11-29: a write outside the worktree" (line 1500); the 2026-12-14 remark on large paragraphs (line 767); the chevrons preference (2026-12-16); and design decisions that quote the person (lines 168, 218, 285, 575). None of these tells an incident followed by a proposal in the sense of the brief, so leaving them out is defensible. The line 767 remark is closest to the SAL-PL-40f/g entries that were included. The person may want it kept. Note that SAL-PL-49f is meant to name the worktree-write gap as an unbuilt security proposal, so it is not lost. - note: Folder names do not clash, and the cited summaries exist   No folder under docs/salon/tasks ends in `-1200-design-frictions`, so moving the drafts overwrites nothing. I spot-checked the summaries the entries name: 20261125-1410-agent-tools, 20261127-0100-one-chat, 20261128-2322-assembled and 20261218-0057-reviewed. All exist. Each front matter says the draft was written later from design.md and that the time of day is not known. The shape follows 20261128-2000-wording-pass: front matter, a title, then `## Friction`. Ticking SAL-PL-49d with `{by SAL-TK-551}` is correct, because the whole step is built. - unverified: Matches between incidents and existing summaries   I did not read the existing task summaries to confirm that each one is the session where its incident arose. I checked only that the files exist. | 161288 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,521 tests passed

## Tool calls

- implement attempt 1: `read_file` 26, `search_files` 19, `list_files` 8, `plan_step` 1, 1 refused
- review attempt 1: `search_files` 12, `list_files` 6, `read_file` 11

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: All 17 Observed sections are drafted, faithfully   I searched design.md for `### Observed`: 17 headings, lines 2756 to 3160. Each one is an entry under `## Friction` in exactly one draft (20261125, 20261215, 20261216, 20261217, 20261218). The second half of "a task was given an address it could not look up" became its own entry: the person's 2026-12-18 words on the plane showing nothing pending, plus its proposal. I compared the entries with section 14 line by line. What happened, the person's dated quotations, the proposals, and the Built/Decided lines (SAL-PL-47i, SAL-PL-47d, SAL-TK-536, SAL-TK-543) are carried over whole. Cross-references such as "section 15" and "section 3's widgets" are rewritten so the entries read on their own. - note: Incidents from other sections are included   From section 3: task names and intervening; the canvas click; the two chats; cannot_do; the archived task a Desk could not open; the pending item at the bottom; SAL-PL-40d/f/g; Specialist definitions (case of the name, approval); SAL-TK-536; SAL-PL-41c/41d/43a. From section 9: SAL-TK-22 and swarms. I checked the quotations against design.md lines 413, 614, 625, 803, 1908-1912, and the bar and archive passage. The 2026-11-26 and 2026-11-27 entries give the change's date as the date of the person's words. That is all design.md gives, and the summary says so. - note: Exclusions are a judgement, and they are disclosed   The author left out: "Found 2026-11-29: a write outside the worktree" (line 1500); the 2026-12-14 remark on large paragraphs (line 767); the chevrons preference (2026-12-16); and design decisions that quote the person (lines 168, 218, 285, 575). None of these tells an incident followed by a proposal in the sense of the brief, so leaving them out is defensible. The line 767 remark is closest to the SAL-PL-40f/g entries that were included. The person may want it kept. Note that SAL-PL-49f is meant to name the worktree-write gap as an unbuilt security proposal, so it is not lost. - note: Folder names do not clash, and the cited summaries exist   No folder under docs/salon/tasks ends in `-1200-design-frictions`, so moving the drafts overwrites nothing. I spot-checked the summaries the entries name: 20261125-1410-agent-tools, 20261127-0100-one-chat, 20261128-2322-assembled and 20261218-0057-reviewed. All exist. Each front matter says the draft was written later from design.md and that the time of day is not known. The shape follows 20261128-2000-wording-pass: front matter, a title, then `## Friction`. Ticking SAL-PL-49d with `{by SAL-TK-551}` is correct, because the whole step is built. - unverified: Matches between incidents and existing summaries   I did not read the existing task summaries to confirm that each one is the session where its incident arose. I checked only that the files exist."

## Files reported changed

- `reports/frictions/20261125-1200-design-frictions/summary.md`
- `reports/frictions/20261126-1200-design-frictions/summary.md`
- `reports/frictions/20261127-1200-design-frictions/summary.md`
- `reports/frictions/20261128-1200-design-frictions/summary.md`
- `reports/frictions/20261215-1200-design-frictions/summary.md`
- `reports/frictions/20261216-1200-design-frictions/summary.md`
- `reports/frictions/20261217-1200-design-frictions/summary.md`
- `reports/frictions/20261218-1200-design-frictions/summary.md`
