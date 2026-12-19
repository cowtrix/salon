---
task: 20261219-2308-reviewed
address: SAL-TK-628
workflow: reviewed
steps: SAL-PL-56a
stopped: reviewed
started: 2026-12-19T12:08:24Z
ended: 2026-12-19T12:18:45Z
branch: sal/tk-628
base: a2eb555036303de471e6c52c4735eba5dc34c506
tokens: 385346
by-model: claude-opus-5-5=85682, claude-sonnet-5-5=213982
budget: 0
---

# Task 20261219-2308-reviewed

## Task

> Goal: give each quotation shown at a plan's waiting gate an exact identity, and give Core and Engine one way to resolve that identity to the recorded passage. It is used later in two ways: to accept a question about a waiting landing (step b), and to reopen the source after the landing has changed (step d). Read docs/salon/plans/SAL-PL-56-ask-about-a-landing.md first, above all "Which words the person saw". This step builds no Ask Desk control, message, conversation metadata or Desk turn: those are steps b to d.
>
> FIRST, RECORD THE PRESENT ROUTE
> Before changing code, trace how a person today gets from a waiting landing to a question to the Desk about one quotation: what they select, copy, retype and lose, and how they get back. Put it in your final message under a heading "Route before". Step e compares against it. Say whether you traced it by reading code or by running it.
>
> WHAT THE CODE DOES NOW (read on the plan's branch)
> - src/Salon.Core/PlanRun.cs: GateQuoted (about line 505) holds Gate, Commit and the ordered Quotes. Its Seq comes from PlanEvent and is assigned by PlanLog.Append. Applying a GateQuoted replaces the earlier one for the same gate and commit (about line 1290), so PlanState.Quoted cannot find a replaced record. The log still has it.
> - PlanState.QuotesOf uses the private ShownAt (about line 1135). For an approval carried to a newer commit, ShownAt falls back to the gate's last quotation, so the record's Commit can differ from the landing's Commit. Take the identity from the GateQuoted actually used, never from landing.Commit.
> - src/Salon.Core/GateQuotes.cs: GateQuote is Source, Text, Found, Left. Source is a caption and two quotations can share it. It is not an identity.
> - src/Salon.Core/PlanView.cs: PlanLandingView.Quotes is filled in LandingOf (about line 447). Waits means shown and at the branch's tip. PlanLandingView.Same decides whether the feed publishes a change.
> - src/Salon.Engine/GateQuoting.cs writes GateQuoted; its callers are PlanBranches.cs, PlanRechecks.cs and GateShowing.cs. GateShowing records again at the same commit when the owner adds to a held gate.
> - A held gate is PlanState.HeldGate. GateShown moves it to Landing. A landing that was never held has no GateShown (see LandingChecked and BranchRechecked in Apply), so do not require that event.
> - src/Salon.Engine/PlanLog.cs: Read() gives all events in order, and Append runs its decision under the plan's lock.
> - src/Salon.Host/FolderTaskFeed.cs (about line 660) builds the PlanView for the page. src/Salon.UI/Components/PlanCommands.razor (line 114) passes landing.Quotes to GateQuoteList.razor.
> - src/Salon.Engine/RepositoryList.cs: ListedRepository is Key and Path. Removing a repository frees its key, and another checkout can then take it.
>
> WANTED
> 1. An identity for one recorded quotation: repository, plan address, gate, full commit, GateQuoted Seq, and position in that event's ordered Quotes. Names and shape are yours.
> 2. The existing landing feed carries what the page needs to name each displayed quotation, taken from the record behind it. The page already knows the repository key and plan address, so they need not be repeated per quotation. A new GateQuoted at the same commit must reach the page even where its text is identical, so PlanLandingView.Same must see the new identity. What the page and `salon plan show` display stays as it is.
> 3. Resolution in Core and Engine, with two uses kept distinct:
>    - For sending: resolves only where the landing is shown, waits at the branch's current tip and is not approved, and the reference names the record now displayed there. It refuses a held, withdrawn, sent-back or otherwise unshown landing, a replaced record, a position out of range, and a quotation that was not found (Found false).
>    - For later reading: finds the GateQuoted by Seq in the plan's log, and checks that gate, commit and position agree with the reference. It returns the recorded passage with its Source, Commit and Left, and says whether it is the current source or an earlier one.
>    Both give a reason on refusal that a caller can tell apart, and no passage text. Neither falls back to another quotation, the checkout, the branch tip or a caption. A log that cannot be read is a refusal, not an exception that reaches the page.
> 4. The repository is resolved through the machine's list (IRepositorySource), not from a path the browser supplies. An unknown key, or a reference made for another repository, reveals nothing. A key now held by a different checkout, even a clone with the same plan log, must not resolve a reference made for the first, so the reference the server resolves must be tied to the registered checkout and not to the key alone. Keeping that binding with a message across restarts is step b.
> 5. Step b must check the sending rule and record the question as one operation while the plan's log is held still. Make the sending rule a decision over a given PlanState and tip, so that b can call it under PlanLog's lock. Do not build the locking here.
>
> TESTS
> Use SimulatedTestRepo and the actual plan log, not hand-made views, for the Engine cases. tests/Salon.Engine.Tests/GateQuoteTests.cs shows a gate reached with Read: lines and then quoted again after the branch moves. GateShowTests.cs shows a held gate and an owner's addition. Cover:
> - two quotations with the same Source and different text, each resolving to its own. Two Read: lines naming the same heading give the same text, so find a way to make the texts differ or record the event through PlanLog.Append;
> - a new GateQuoted at the same commit: the old reference is refused for sending, and still reads its original text as an earlier source;
> - a held gate: refused for sending until shown, then accepted; and a landing shown with no GateShown event: accepted;
> - a landing replaced at a new commit: the old reference is refused for sending and reads as earlier;
> - an approval carried to a newer commit: the identity names the commit of the record;
> - a wrong repository, a key reassigned to a clone, and fabricated references (wrong plan, gate, commit, Seq or position): no passage in the result or in its reason;
> - a cut quotation keeps Left;
> - the feed's view carries the identity, and Same tells two records apart.
> No sleeps, no live provider and no new process test.
>
> DOCUMENT
> In docs/salon/concepts/SAL-CN-10-gate.md, near the paragraphs on what a gate quotes, describe the difference between a current source and an earlier one: what makes a quotation current, what replaces it, and that the earlier record stays in the plan's log and is read from there. Describe only what this step builds. Do not say that the page can ask the Desk yet.
>
> LIMITS
> Change only paths in the plan's territory: src/Salon.Core, Salon.Engine, Salon.Host, Salon.UI, Salon.Cli and Salon.Mock; tests/Salon.Core.Tests, Salon.Engine.Tests, Salon.Host.Tests and Salon.UI.Tests; docs/salon/manual/page.md, docs/salon/manual/server.md, docs/salon/styles/layout.md and docs/salon/concepts/SAL-CN-10-gate.md. Older plan logs must read as before.
>
> DONE WHEN
> The cases above pass with the existing suites, SAL-CN-10 is updated, and your final message holds "Route before", the names of the identity and of the two resolving calls for steps b and d to use, and anything in the plan's text that the code contradicts.
>
> The step's line, as the user approved it: **Identify the displayed quotation.** Reproduce the present route from a waiting landing to a Desk question. In Core and Engine resolve one recorded source as above, for sending and for later reading. Carry its identity through the existing landing feed. Exercise two same-named passages, a new quotation at the same commit, a held gate and an earlier landing replaced at a new commit. A wrong repository or a fabricated reference reveals no passage. Use simulated source control and the actual plan log. Describe the distinction between a current and earlier source in SAL-CN-10.
>
> This is step SAL-PL-56a of the plan in docs/salon/plans/SAL-PL-56-ask-about-a-landing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Writing up now: step `a` (`SAL-PL-56a`) is built and ticked in the plan.  Each quotation at a waiting gate now has an exact identity, and Core and Engine can resolve it to the recorded passage. The build passed, and so did the selected test classes, including the new ones. I did not run the full suite, which salon's check does. I updated `SAL-CN-10` to describe current and earlier sources. What the page and `salon plan show` display is unchanged.  ## Route before I traced this mostly by reading code. I also opened a waiting landing in a made-up world (`gate-asks`, list view), but did not copy a quotation or send a question.  1. **Select:** the person selects the waiting step. The right-hand column shows "Landing" with each quotation as a preview and an expand control. No quotation has a copy button or a reference. 2. **Listener:** the command bar now addresses the plan's owner, and the column offers "Message Owner of DEM-PL-1", not the Desk. 3. **Copy:** they open the quotation, select the text and copy it. 4. **Switch to the Desk:** they pick the Desk, for example from the column's breadcrumb. The column then shows the Desk, so the landing is no longer on screen. 5. **Retype:** they paste the text, type the plan, gate and which quotation (perhaps the commit too), then the question. 6. **Get back:** they select the step again, which points the command bar back at the owner.  Nothing records which version of the quotation they asked about. Once the landing changes, the page can't reopen the earlier one.  ## Names for steps `b` and `d` - **Identity:** `QuoteReference`, which the landing view gives through `PlanLandingView.ReferenceTo(repository, plan, position)`. - **Resolve for sending:** `GateSources.ForSending(reference)`. - **Resolve for later reading:** `GateSources.ForReading(reference)`. - **Under the log's lock (step `b`):** `QuoteSources.ForSending(state, tip, reference)`. It does not check the repository or checkout, so step `b` must do that itself.  ## Plan text against the code I found no outright contradiction. The plan says to use the repository identity, but salon only has a repository's key and registered path. I tied each reference to the key and a hash of that path.  ## Limits - **Same folder:** a different checkout later put at the same path, under the same key and with the same plan log, would not be told apart. - **Restarts:** keeping the checkout binding across restarts is left to step `b`. - **Made-up worlds:** their landings carry no quotation identity yet, so step `c` or `e` will need to add it to try the control there. | 213982 | 3946b44e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: A branch that cannot be resolved reads as an earlier source   src/Salon.Engine/GateSources.cs, Tip: every SourceControlException becomes a null tip. ForReading then returns Current = false for a quotation whose landing still waits, and ForSending gives NotShown. Git's ResolveBranch throws the same exception for a deleted branch and for a failed call, so a passing git failure labels a current source as earlier. No passage is leaked and nothing is sent wrongly, and a landed plan whose branch was deleted does need to stay readable. But the summary of QuoteRefusal.Unreadable in src/Salon.Core/QuoteSources.cs says it covers a branch that cannot be read, which this path does not do. Before step SAL-PL-56d shows 'earlier' to the person, refuse or mark currency as unknown where state.Landing is set and the tip is null, or correct the summary. - follow-up: SAL-CN-10: withdrawing only the approval keeps the source   docs/salon/concepts/SAL-CN-10-gate.md says a quotation becomes an earlier source once its landing is withdrawn. LandingWithdrawn with Shown = true (PlanLandings.cs, an unanswered choice or a barred Specialist) withdraws the approval and leaves the landing shown, so its quotations stay current and may be sent from again. The code is right and the sentence is too broad. Step SAL-PL-56b or SAL-PL-56d can say 'withdrawn and no longer shown' when it next edits the page's documents, if its territory allows it. - follow-up: Step b must check the checkout itself under the lock   QuoteSources.ForSending(state, tip, reference) ignores Repository and Checkout, as its summary says. Only GateSources.ForSending checks them, and it reads the log without the lock. Step SAL-PL-56b must compare GateSources.CheckoutOf(listed.Path) with the reference inside its acceptance operation, or a key reassigned between the two would be accepted. | 171364 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6BC0426A1CE66984`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,280 tests passed

## Tool calls

- implement attempt 1: `read_file` 24, `search_files` 23, `build` 1, `test` 1, `look` 3, `plan_step` 1
- review attempt 1: `read_file` 5, `search_files` 11, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: A branch that cannot be resolved reads as an earlier source   src/Salon.Engine/GateSources.cs, Tip: every SourceControlException becomes a null tip. ForReading then returns Current = false for a quotation whose landing still waits, and ForSending gives NotShown. Git's ResolveBranch throws the same exception for a deleted branch and for a failed call, so a passing git failure labels a current source as earlier. No passage is leaked and nothing is sent wrongly, and a landed plan whose branch was deleted does need to stay readable. But the summary of QuoteRefusal.Unreadable in src/Salon.Core/QuoteSources.cs says it covers a branch that cannot be read, which this path does not do. Before step SAL-PL-56d shows 'earlier' to the person, refuse or mark currency as unknown where state.Landing is set and the tip is null, or correct the summary. - follow-up: SAL-CN-10: withdrawing only the approval keeps the source   docs/salon/concepts/SAL-CN-10-gate.md says a quotation becomes an earlier source once its landing is withdrawn. LandingWithdrawn with Shown = true (PlanLandings.cs, an unanswered choice or a barred Specialist) withdraws the approval and leaves the landing shown, so its quotations stay current and may be sent from again. The code is right and the sentence is too broad. Step SAL-PL-56b or SAL-PL-56d can say 'withdrawn and no longer shown' when it next edits the page's documents, if its territory allows it. - follow-up: Step b must check the checkout itself under the lock   QuoteSources.ForSending(state, tip, reference) ignores Repository and Checkout, as its summary says. Only GateSources.ForSending checks them, and it reads the log without the lock. Step SAL-PL-56b must compare GateSources.CheckoutOf(listed.Path) with the reference inside its acceptance operation, or a key reassigned between the two would be accepted."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/QuoteSources.cs`
- `src/Salon.Engine/GateSources.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Engine.Tests/GateSourceTests.cs`
- `tests/Salon.Host.Tests/GateSourceFeedTests.cs`
