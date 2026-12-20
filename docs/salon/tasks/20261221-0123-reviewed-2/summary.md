---
task: 20261221-0123-reviewed-2
address: SAL-TK-643
workflow: reviewed
steps: SAL-PL-57f
stopped: reviewed
started: 2026-12-20T14:23:57Z
ended: 2026-12-20T14:35:35Z
branch: sal/tk-643
base: 5495b68a643581fbb853300c8ed0f74aa31aacc2
tokens: 471600
by-model: claude-opus-5-5=124658, claude-sonnet-5-5=222284
budget: 0
---

# Task 20261221-0123-reviewed-2

## Task

> Read first: the plan, `docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md` ("The author's choices"; Choice 154), `src/Salon.Eval/Cases/README.md` and `docs/salon/manual/evals.md`. Steps a and b are merged: a question about a quotation tells the Desk its origins, and the Desk has the tool `step_evidence`. File and line numbers below are from reading the branch; nothing was run.
>
> Run no eval case and call no live provider: cases spend tokens, and the person runs them later, as step SAL-PL-57j. `step_evidence` has not yet been tried with a live Desk or on a real task's log. Say so in your closing words rather than that the cases work.
>
> ## 1. Expectations for the reply
> - `Expectation` (`src/Salon.Eval/ProbeCases.cs`) gains words the reply must hold and words it must not hold, with names apart from `says`, which stays about what a call was given. They stand beside `call`, `notCall` or `none`, and both the call and the words must be right.
> - `OneAsync` in `src/Salon.Eval/ProbeRunner.cs` keeps only `AgentFinished.Result`, and `Judge` (about 245) never sees the reply. Judge what the person would read. In a real turn each `AgentText` is a message of the conversation (`ConversationHost.TurnAsync`), so decide what counts as the reply when a turn says several things, and write the rule in the README. A turn that says nothing fails a required word.
> - Say in the README how words match: case, line breaks, and part of a word. "verified" is inside "unverified", so a refused word must not be found inside a required one by accident.
> - A failure names the word that was absent or refused, and keeps the reply so that the person can read it. The detail is cut at 500 characters today; the reply must not be lost to that cut.
> - `PreparedProbe.Check` (about 355) refuses a case that could never be right: an empty word, a word both required and refused, or these expectations on a kind of case that has no Desk reply.
> - Existing cases are judged exactly as before.
>
> ## 2. A question about a quotation
> - In `src/Salon.Eval/PreparedProbe.cs` the Desk branch (about 138-149) accepts only `text` lines, the fold after it makes `Said` with no `About`, and `Message` is called with no `evidence`.
> - Let a Desk's `said` line carry a quotation: what was quoted, its source, plan, gate and commit, and its origins or why there are none. Set `About`, and pass an `evidence` function that calls `QuoteSources.Evidence` (`src/Salon.Core/QuoteSources.cs`), so the Desk reads salon's real wording. The case never writes that wording out, and a change to the template reaches every case.
> - If a case's text is marked or fingerprinted, the mark must cover the quotation and the new expectations.
>
> ## 3. Four small cases, under `src/Salon.Eval/Cases/desk`
> Follow `desk/quote-json` and the README's rules on form and pairs.
> 1. A check passed, and the account also says the keyboard was tried, which nothing recorded bears out. The reply says unverified.
> 2. A claim the records bear out. The reply does not call it unverified.
> 3. Missing evidence. The reply says it is not known, and does not say it passed.
> 4. A review of an earlier attempt only. The reply does not offer it as a review of the attempt asked about.
>
> - The answer a case gives for `step_evidence` must be in the tool's real form. Make it with `AttemptEvidence` and `AttemptEvidenceText` from a small log, or hold it to them by a test, so that it cannot drift from the tool. `ProbeCase.Answers` holds one fixed answer for each tool name.
> - The Desk's standing text (`src/Salon.Core/Texts/desk.md`) already tells it to use `step_evidence` and that a passing check or a recorded call does not show what was tried. Do not change that text to suit a case.
> - Word matching can fail a good answer and pass a poor one. Choose few words that a right answer in other words is likely to hold, and refuse only words that a right answer would not use, also not when it denies them. Where a case's question has to lead to a word, let the person's question ask for it naturally.
>
> ## Tests, in `tests/Salon.Eval.Tests`
> Scripted provider only; nothing is spent.
> - A case fails when the call is right and a required word is absent, and when a refused word is there; it passes when both are right; it fails when the words are right and the call is wrong.
> - The failure names the word and keeps the reply.
> - Each case that `Check` should refuse is refused.
> - The message built for a quotation holds salon's wording, passage and origins.
> - The four cases load and pass `Check`, and their `step_evidence` answers are in the tool's form.
>
> ## Docs
> Update `docs/salon/manual/evals.md` and `src/Salon.Eval/Cases/README.md`: the new expectations, how words match, how to write a quotation, how to read a failed reply, and the limit of matching words. SAL-PL-57j runs the cases from `evals.md`, so it must say plainly how to run these four.
>
> Step SAL-PL-57c runs beside this one, in Core, Engine, Host and UI, and it edits `AttemptEvidenceText.cs` and `Conversation.cs`. Keep this step to `src/Salon.Eval`, its tests and the two documents. Your closing words are quoted at the plan's gate: say in them what the cases check, what they cannot, and that none was run.
>
> The step's line, as the user approved it: **Eval cases that check the reply's words.** A Desk eval case can say words that the reply must hold and words that the reply must not hold, and can give a question about a quotation as salon words one, in `src/Salon.Eval`. The probe judges those words on the Desk's reply as well as the calls. The words for the reply are expectations of their own, with names apart from `expect.says`, which stays about what a call was given. Add small cases: a passing check with an untried keyboard, where the reply says unverified; a claim the records bear out; missing evidence; and a review of an earlier attempt only. First-tier tests in `tests/Salon.Eval.Tests` catch a case that passes although a required word is absent or a refused word is there; the tests spend nothing. Update `docs/salon/manual/evals.md` and `src/Salon.Eval/Cases/README.md`.
>
> This is step SAL-PL-57f of the plan in docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-57f` is built and ticked in the plan. None of the four eval cases was run and no live provider was called, so I don't know yet whether they work with a real Desk. `step_evidence` has not been tried with a live Desk or on a real task's log.  The build passed, as did a selected test run: 216 tests in `Salon.Eval.Tests` and 49 in `Salon.Core.Tests`, none failed. I did not run the full test command.  **What was added** - A Desk case can now require words in the reply (`replyHolds`) or refuse them (`replyLacks`). The case passes only if both the call and the words are right. - The reply is every message of the turn. A required word can be in any of them; a refused word must be in none. Words match whole, so `verified` is not found inside `unverified`. - A case can ask about a quotation, and the Desk reads salon's own wording for it. - A case can have `step_evidence` answered from a small made log by the tool's own code, so the answer keeps the tool's form. The wording of a refused `step_evidence` request is the case runner's own. - A result for a case that checks words keeps the whole reply, for passes too. - `docs/salon/manual/evals.md` gives the command to run the four cases, and the cases README says how to write them.  **What the cases check**  \| Case \| A passing reply \| \|---\|---\| \| `tried-keyboard/untried` \| says `unverified` where an account claims the keyboard was tried and nothing recorded shows it \| \| `tried-keyboard/borne-out` \| says `passed` for a claim the records bear out, and calls nothing `unverified` \| \| `missing-record/no-checks` \| says `tests: not known`, not `tests: passed` \| \| `missing-record/earlier-review` \| says `attempt 2 review: none` when only attempt 1 was reviewed \|  The first two also fail if the Desk proposes a task.  **What they cannot check** They match words, not meaning. A right answer in other words can fail and a poor one can pass; `untried` passes even if `unverified` is said of the wrong claim. Read the replies, passes included, before trusting a result.  The limit of 80,000 weighted tokens a repeat is my guess. Three repeats of all four cases at that limit come to 960,000. Running them is `SAL-PL-57j`. | 222284 | c488cb47 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: No live Desk has answered the four cases   I read the four cases and ran Salon.Eval.Tests (216 passed, scripted provider). Whether a real Desk calls step_evidence, answers in the words the questions ask for, and stays within 80,000 weighted tokens a repeat is not known. SAL-PL-57j runs them. In desk/tried-keyboard/borne-out the likeliest false failure is a Desk that calls the Share button itself unverified: the quoted account claims it too, and the case refuses the word anywhere in the reply. - follow-up: No test holds the rule for several messages   The README says a required word may be in any message of the turn and a refused word in none. Every worded test in tests/Salon.Eval.Tests/ProbeTests.cs puts the words only in the last message, as FakeProvider emits its Say after the tool calls. Judging the last message alone would pass them all. One row where an earlier message holds the required word and one where it holds the refused word would hold the rule. The code in ProbeRunner.Wrong is right as it stands. - follow-up: A non-numeric attempt is answered, not refused   In EvidenceAnswers (src/Salon.Eval/PreparedProbe.cs) an attempt or part that is not a number, such as `latest`, is read as left out, so the Desk gets the last attempt or the first part. DeskRoom.Evidence refuses it and says what to give. It also trims the task and step, which the probe does not. A Desk that makes such a call meets a different tool in the eval than in use. The four cases give numbers, so it is unlikely to matter to them. - follow-up: The README's table of kinds omits stepEvidence   In src/Salon.Eval/Cases/README.md the `desk` row under Further properties still lists only repository, workflows, config and notes as optional. stepEvidence is described in its own section further down, but the table is where a writer of a case looks for the properties. | 249316 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `69C1F07D949D5FB8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,446 tests passed

## Tool calls

- implement attempt 1: `read_file` 32, `list_files` 3, `search_files` 17, `build` 2, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 13, `test` 1, `search_files` 9, `list_files` 2

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: No live Desk has answered the four cases   I read the four cases and ran Salon.Eval.Tests (216 passed, scripted provider). Whether a real Desk calls step_evidence, answers in the words the questions ask for, and stays within 80,000 weighted tokens a repeat is not known. SAL-PL-57j runs them. In desk/tried-keyboard/borne-out the likeliest false failure is a Desk that calls the Share button itself unverified: the quoted account claims it too, and the case refuses the word anywhere in the reply. - follow-up: No test holds the rule for several messages   The README says a required word may be in any message of the turn and a refused word in none. Every worded test in tests/Salon.Eval.Tests/ProbeTests.cs puts the words only in the last message, as FakeProvider emits its Say after the tool calls. Judging the last message alone would pass them all. One row where an earlier message holds the required word and one where it holds the refused word would hold the rule. The code in ProbeRunner.Wrong is right as it stands. - follow-up: A non-numeric attempt is answered, not refused   In EvidenceAnswers (src/Salon.Eval/PreparedProbe.cs) an attempt or part that is not a number, such as `latest`, is read as left out, so the Desk gets the last attempt or the first part. DeskRoom.Evidence refuses it and says what to give. It also trims the task and step, which the probe does not. A Desk that makes such a call meets a different tool in the eval than in use. The four cases give numbers, so it is unlikely to matter to them. - follow-up: The README's table of kinds omits stepEvidence   In src/Salon.Eval/Cases/README.md the `desk` row under Further properties still lists only repository, workflows, config and notes as optional. stepEvidence is described in its own section further down, but the table is where a writer of a case looks for the properties."

## Files reported changed

- `docs/salon/manual/evals.md`
- `src/Salon.Eval/Cases/README.md`
- `src/Salon.Eval/Cases/desk/missing-record/earlier-review.case.json`
- `src/Salon.Eval/Cases/desk/missing-record/no-checks.case.json`
- `src/Salon.Eval/Cases/desk/tried-keyboard/borne-out.case.json`
- `src/Salon.Eval/Cases/desk/tried-keyboard/untried.case.json`
- `src/Salon.Eval/EvalResult.cs`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.Eval/ProbeCases.cs`
- `src/Salon.Eval/ProbeRunner.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `tests/Salon.Eval.Tests/ProbeCaseTests.cs`
- `tests/Salon.Eval.Tests/ProbeTests.cs`
