---
plan: SAL-PL-57
outcome: landed
approved: 2026-12-20T12:56:04Z
ended: 2026-12-21T10:49:50Z
branch: sal/pl-57
into: main
base: 30845631a0521b6480a5c745e8a87640bd12e51e
tokens: 5885367
budget: 8544679
---

# Plan SAL-PL-57

Landed: its last gate, h, landed in main. At that landing these waited on the person to be marked done: SAL-PL-57j.

## Steps

- **a** **Record references and account origins.** `src/Salon.Core` defines the one reference of `docs/salon/concepts/SAL-CN-16-reference.md` and its reading from values, and `src/Salon.Engine` reads a task's or plan's log for a reference, checking repository and checkout as `GateSources` does. `PlanLog` gives its identity as `TaskArchive.Identity` does. A new `QuoteReference` carries the plan log's identity, an older one is still read, and a replaced plan log is refused in words apart from those for a landing quoted again. `GateQuoting` records, as an optional field of each `account of` quotation in `GateQuoted`, a reference to the `StepFinished` of every account quoted. Core also gives the origins of a quotation: the recorded references, or for an older quotation the one finish of the step's tasks whose recorded words match, marked as matched by words; a cut passage is matched by its start. No origin is given where two finishes match or none does, for another kind of quotation, or where a reference does not resolve, and the answer says which. A question about a quotation tells the Desk the origins, or why there are none (`QuoteSources.Evidence` and its template). The step changes `src/Salon.Core`, `src/Salon.Engine`, `src/Salon.Host` and `src/Salon.Mock`. Tests: a replaced, missing and unreadable record each reported as such, an older quotation reference still read, two attempts with the same words, a step built by two tasks, an older plan log with no origins, and a later attempt made after the quotation. Update `docs/salon/concepts/SAL-CN-10-gate.md`, "A question about a quoted passage" in `docs/salon/manual/server.md`, which says what the Desk is given, `docs/salon/manual/page.md`, "Ask about a landing", whose reasons why a quotation cannot be read, and when the question and the answer stay, gain the replaced plan log, and `docs/salon/concepts/SAL-CN-16-reference.md`, whose "Not built yet" line goes. Add SAL-CN-16, and the missing SAL-CN-15, to the table of concepts in `docs/salon/README.md`.
  Size: large. SAL-TK-636 (490,976 weighted tokens): merged.
- **b** **The step_evidence tool.** The Desk gets `step_evidence`, taking a task, a step and optionally an attempt and a part, in `src/Salon.Core/Desk.cs`, `DeskRoom`, `McpToolServer`, the Desk's standing text and `ProbeTools.Reading`. Core holds the evidence reader, built on `StepSelection` as `salon explain` is, and `src/Salon.Cli` output does not change. The reader reads the task's log with the reading `SAL-PL-57a` defines. The answer cites every start under the attempt by its `StepStarted` record, as `SAL-CN-16` cites one, and keeps apart check results (passes, failures and skips), reviewers' verdicts and findings, author's claims and recorded tool use, as under "The author's choices". The answer holds nothing that "The author's choices" leaves out. Each part holds at most 12,000 characters and says how many parts there are and what the others hold. An unknown task, step, attempt or part is refused, and so is a task of another repository. A record that is missing, unreadable or in conflict is said to be so. The Desk's text tells the Desk to use `step_evidence` for such a question, and that a passing check or a recorded call does not show what was tried. Tests: a passing check beside a claim that nothing checked; an interrupted attempt with two starts; a review of an earlier attempt never offered for a later one; a check begun from another commit marked; a secret put in a call's arguments and a check's output absent from every part; and an answer longer than one part. Update `docs/salon/manual/server.md`, and add `step_evidence` to the list of tools that are not scored under "Commands" in `docs/salon/manual/evals.md`.
  Size: large. SAL-TK-637 (975,098 weighted tokens): merged.
- **c** **Open the evidence from the reply.** salon records in the Desk's conversation log which starts `step_evidence` gave during a turn, as the `shown` link of `SAL-CN-16`: a full reference, of the form `SAL-PL-57a` defines, to each `StepStarted`. The step adds no reference type. The reply shows a button for each, made from the record and never from the reply's words. The button opens the evidence in the page's reading dialog, drawn from the reader of `SAL-PL-57b`, and closing returns focus to the button. The dialog, which `SAL-PL-57d` uses, says when the record is replaced, missing or unreadable, or the key names another checkout, and shows no other attempt in place of the one named. A session that was given evidence is marked with its checkout, as a session told of a quoted passage is, so another checkout holding the key sees neither the replies, proposals, forks nor evidence. The step changes `src/Salon.Core`, `src/Salon.Engine`, `src/Salon.Host` and `src/Salon.UI`. Tests: the links after a restart and after a further attempt, a key reused by a clone, and a reply whose words name a task it never read. Where the buttons stand follows "Where each thing is read and answered" in `docs/salon/styles/layout.md`; the step updates that rule, `docs/salon/manual/server.md` and, under a new heading `Follow a claim to its evidence`, `docs/salon/manual/page.md`.
  Size: large. SAL-TK-642 (784,835 weighted tokens): merged.
- **d** **Evidence beside an account quotation.** An `account of` quotation of a waiting landing gets an "Evidence" button in the right-hand column, on the plan and on the gate's step (`GateQuoteList`, `src/Salon.Host`). The button opens the dialog of `SAL-PL-57c` on the origin references `SAL-PL-57a` gives, one for each task, each shown as the attempt that its `StepFinished` ended, with no agent turn and no change of selection. The step adds no reference type. A quotation of another kind has no button. Where no attempt can be told, the dialog says why. Tests: a paused Desk, a read-only server and a step built by two tasks. Keep "What the person reads or starts stays on the page" in `docs/salon/styles/layout.md`. Update that file and `docs/salon/manual/page.md`.
  Size: small. SAL-TK-644 (776,445 weighted tokens): merged.
- **e** **Keep the landing beside the reply.** After a question about a quotation is sent, the selection stays and the command bar's panel is open on the repository's Desk, names the Desk as listener, and shows the question, the reply and the evidence buttons of `SAL-PL-57c`. The panel offers a way back to the selection's own listener, and a change of selection turns the bar back too. A line typed while the bar is held on the Desk goes to the Desk. An ordinary draft written before is not in that box, and is there again when the bar turns back. At 640 pixels and below, the panel stays open after Send and closing the panel shows the landing. A send that is refused behaves as today. The step changes `src/Salon.UI` and `src/Salon.Mock`. Tests through the shared interaction: the selection and both drafts after Send, the way back, and a line sent while held. Follow "The command bar" and "Width" in `docs/salon/styles/layout.md`, and change "The command bar" there to say when the bar is held on the Desk. Update `docs/salon/manual/page.md`, "Ask about a landing".
  Size: unmarked. SAL-TK-645 (246,186 weighted tokens): merged.
- **f** **Eval cases that check the reply's words.** A Desk eval case can say words that the reply must hold and words that the reply must not hold, and can give a question about a quotation as salon words one, in `src/Salon.Eval`. The probe judges those words on the Desk's reply as well as the calls. The words for the reply are expectations of their own, with names apart from `expect.says`, which stays about what a call was given. Add small cases: a passing check with an untried keyboard, where the reply says unverified; a claim the records bear out; missing evidence; and a review of an earlier attempt only. First-tier tests in `tests/Salon.Eval.Tests` catch a case that passes although a required word is absent or a refused word is there; the tests spend nothing. Update `docs/salon/manual/evals.md` and `src/Salon.Eval/Cases/README.md`.
  Size: unmarked. SAL-TK-643 (471,600 weighted tokens): merged.
- **g** **Walk from a claim to its evidence.** Extend a mock scene in `src/Salon.Mock` with an account that claims the checks passed and the keyboard was tried, and with evidence that bears out only the first. Walk asking, reading the reply, opening the evidence and returning, in the plane and the list, at desktop width and below 640 pixels, and by keyboard. Mend what gets in the way. A test in `tests/Salon.Host.Tests` runs the real path with the actual plan and task logs and a capturing provider: ask, call `step_evidence`, restart, and open the same start from the reply. The task's final message holds what was seen, what was not, and how many times the person had to copy an id, restate the subject or hunt for a source.
  Size: unmarked. SAL-TK-646 (736,451 weighted tokens): merged.
- **k** **Make the Desk eval cases fair.** In `src/Salon.Eval/Cases/desk/tried-keyboard/borne-out.case.json` the quoted account claims only what the case's checks ran, so that a Desk which rightly calls another claim unverified does not fail. The probe's `step_evidence` refuses an attempt or part that is not a number, and trims the task and step, as `DeskRoom` does. Tests in `tests/Salon.Eval.Tests` hold that a required word counts in an earlier message of the turn, and that a refused word there fails the case. The `desk` row of the table of kinds in `src/Salon.Eval/Cases/README.md` names `stepEvidence`. No case is run.
  Size: small. SAL-TK-650 (209,354 weighted tokens): merged.
- **h** **Follow a claim to its evidence.** The person judges whether the journey tells a passing check from an untested claim and keeps the landing in reach.
  Landed 2026-12-21T10:49:50Z.
- **j** **Run the new Desk eval cases.** Run the cases of `SAL-PL-57f` as `docs/salon/manual/evals.md` says, and read the replies of any that fail. Each run spends tokens.
  Not done.

## Landings

- 2026-12-21T10:47:29Z gate h: approved by cowtrix.
- 2026-12-21T10:48:53Z gate h: checks at ff662b78078b. No check was run there. Carried: 'build' passed at 36318eddb0c8 (6 paths changed since); 'test' passed at 36318eddb0c8 (6 paths changed since).
- 2026-12-21T10:49:50Z gate h: landed.

## Carried after taking in

- 2026-12-21T10:48:02Z checks at ff662b78078b. No check was run there. Carried: 'build' passed at 36318eddb0c8 (6 paths changed since); 'test' passed at 36318eddb0c8 (6 paths changed since).

## Changes

- 2026-12-20T14:38:02Z change 1 proposed: One eval case can fail a right answer; mend it, and three small gaps, before you spend tokens running the cases in SAL-PL-57j.
  - Added: - [ ] [[k]] {after f; small} **Make the Desk eval cases fair.** In `src/Salon.Eval/Cases/desk/tried-keyboard/borne-out.case.json` the quoted account claims only what the case's checks ran, so that a Desk which rightly calls another claim unverified does not fail. The probe's `step_evidence` refuses an attempt or part that is not a number, and trims the task and step, as `DeskRoom` does. Tests in `tests/Salon.Eval.Tests` hold that a required word counts in an earlier message of the turn, and that a refused word there fails the case. The `desk` row of the table of kinds in `src/Salon.Eval/Cases/README.md` names `stepEvidence`. No case is run.
  - Changed h, which was: - [ ] [[h]] {after g; gate} **Follow a claim to its evidence.** The person judges whether the journey tells a passing check from an untested claim and keeps the landing in reach. - Read: `docs/salon/manual/page.md`, "Follow a claim to its evidence" - Read: `docs/salon/manual/page.md`, "Ask about a landing" - Read: account of SAL-PL-57g - Read: account of SAL-PL-57f
  - and would be: - [ ] [[h]] {after g, k; gate} **Follow a claim to its evidence.** The person judges whether the journey tells a passing check from an untested claim and keeps the landing in reach. - Read: `docs/salon/manual/page.md`, "Follow a claim to its evidence" - Read: `docs/salon/manual/page.md`, "Ask about a landing" - Read: account of SAL-PL-57g - Read: account of SAL-PL-57f
- 2026-12-20T23:58:08Z change 1: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

5,885,367 of 8,544,679 weighted tokens used: 4,690,945 by its tasks, 1,194,422 by its owner's turns.
- Approved with 8,544,679 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-636: refused 2, review finding 1.
- SAL-TK-637: refused 5, waited 1, review finding 1.
- SAL-TK-642: refused 3, review finding 1.
- SAL-TK-643: review finding 1.
- SAL-TK-644: refused 4, waited 1, stopped 1, review finding 1.
- SAL-TK-645: refused 2, review finding 1.
- SAL-TK-646: refused 11, went round 1, nothing new 4, waited 2, stopped 1, review finding 1.
- SAL-TK-650: refused 4, waited 1, review finding 1.
