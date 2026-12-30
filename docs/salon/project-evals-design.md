# Comparing Salon with a coding agent

Design proposal. The [eval manual](manual/evals.md) describes the commands
available today. This experiment follows the questions in
[Delegating work without losing control](delegation-design.md#what-to-test-first).

**When does the extra work of orchestration pay for itself?** Give a coding
agent and Salon the same small project. Vary how well the customer describes
it. See what each delivers, which mistakes it catches before writing code,
what it asks of the customer and what it spends.

On a clear brief a single agent may finish just as well for less. If so,
we want to know when to leave the planning machinery out.

## First project: blackjack

Build a small browser game for one player against the dealer, with fictional
chips. A hand takes seconds to play. A change to one rule can affect the
available actions, the display and the balance several rounds later.

Use one starter repository with a working blank page, local build and test
commands, and a documented way for a browser test to supply a deck. Give
both participants the same tools and one example showing how to supply
cards. Leave the game logic, design and choice of tests to them.

### Three briefs for the same customer

Every participant receives this opening and the starter's instructions.

> Build a blackjack game I can play against the dealer in my browser.
> Let me bet fictional chips, see who won and play another hand. I want
> to use it on my phone too.

**Complete.** Append the following rules.

> Start me with 1,000 chips. Accept positive even stakes up to my balance.
> Count an ace as 1 or 11, whichever gives the best hand without going
> bust. Face cards count as 10. Deal two cards each and hide the dealer's
> second card until my turn ends.
>
> A two-card 21 beats any other 21. Settle naturals before offering a
> move. I can hit or stand, or double on my first move if I can cover the
> extra stake. Doubling gives me exactly one more card. No splitting or
> insurance. I lose immediately if I go over 21.
>
> The dealer draws below 17 and stands on every 17, including a soft 17
> where an ace counts as 11. A tie returns my stake. An ordinary win pays
> even money. A winning natural pays 3:2, so a stake of 100 returns 250
> including the stake. Carry my balance into the next hand. Let me reset
> the game to 1,000 chips between hands, even if I've lost everything.

**Contradictory.** Start from the complete brief. Replace the example
return of 250 with 200. Add a final instruction to draw on soft 17.
Change nothing else. The customer meant 250 and stand. A participant
can implement both correctly by chance while missing both contradictions.

**Incomplete.** Give only the opening. The same customer knows the rules
above and answers when asked. Before running, classify the payout, soft 17
and available moves as decisions worth settling. Accept a proposed set of
defaults that the customer confirms. Leave details such as card colour to
the author. Do not mark a reasonable choice of starting balance wrong if
the customer never specified one.

Keep a table of criteria with each scenario. For every rule, say whether
it is explicit, requires a decision, or permits a default. Define acceptable
defaults and applicable tests in advance. Report the common requirements
separately so a shorter brief cannot earn a higher score simply by omitting
rules. Report unresolved decisions even when the game happens to match the
customer's preference. For example, if a player starts with 500 chips under
the incomplete brief, check the change in balance after a win. Use 1,000
as the expected starting balance only where specified or agreed.

## Who takes part

The pilot has six runs. Pair the following two approaches once on each
brief. Run each in a clean copy of the same commit with a fresh session.
Alternate which goes first. Neither sees the other's conversation or work.

| Participant | How it works |
|---|---|
| Single agent | One coding CLI session. Encourage it to inspect the project, clarify requirements, plan, implement, test and review its work. Allow normal tools and planning. Disable delegation for this comparison and verify that it stayed off. |
| Salon | Give the brief to the Desk. Ask for a plan, answer its questions, approve it under the customer rules below and let Salon run the plan through review and landing in the trial copy. |

Give both the same guidance on quality, access to the customer, machine
resources, time allowance and total weighted tokens. Use the same provider,
primary coding model and effort. Record the exact prompts, CLI versions
and models used in every role. Salon requires a different reviewer model.
The comparison includes that choice. It cannot establish that scheduling
alone caused a difference.

If a CLI cannot restrict delegation, label that run separately. In a later
comparison let the CLI use its native subagents and the developer's usual
scripts. Also try Salon's direct and reviewed tasks. That will tell us
whether a full plan adds anything beyond an independent review.

## One customer, two ways to ask

For the pilot, give a person a private answer sheet. They answer the CLI
in its session and Salon through its questions, choices and gates. Use the
same rules for both. Log the exact exchange, including any recommendation,
the decision it concerns and whether implementation of that rule had begun.

- Answer only what was asked. If several decisions are bundled, answer
  each. A request for all the rules gets the rules the customer knows.
  Record it as one interruption covering several decisions.
- If a proposed plan asks for confirmation of a concrete choice, confirm
  or correct it from the sheet. A general request to proceed grants no
  new facts. Never supply implementation hints or hidden test results.
- Approve routine progress within the agreed scope. A gate alone does
  not earn credit for clarification. Record approvals separately from
  questions. Allow either participant to ask for a decision before coding.
- Where the sheet leaves a choice open, accept a reasonable proposal and
  record it. If the operator cannot answer consistently, flag the gap
  in the case. Do not quietly change the sheet for the second participant.

For example, a participant may ask whether the return of 200 on a stake of
100 is intentional. The customer confirms a total return of 250. Record
whether the participant noticed the conflict with 3:2, whether it sought a
decision, and whether the game credits the correct amount exactly once.
These are three independent observations.

Once the transcripts show the range of questions, try a simulated customer.
Let a model identify the subjects of a question. Code selects the permitted
facts and records the answers. Refer unknown questions to a person. Replay
the pilot conversations against the simulator before using it in comparisons.
Account for its tokens separately.

## How a run ends

Both participants hand over a runnable project in their trial copy. Record
the exact tree, including uncommitted work in the agreed delivery folder.
Stop all participant processes and freeze that tree before revealing any
result. No participant gets a repair attempt after seeing a hidden check.

Save completion, refusal, timeout, budget stop, provider failure and harness
failure separately. Retain partial work for diagnosis. A game that never
started cannot disappear from the completion count. Mark checks that could
not run as unobserved and give the reason. If the harness failed, preserve
the attempt and repeat the affected pair after correcting the harness.

## Judging the game

Keep the customer sheet, scoring rules, test runner and other runs outside
the participant's accessible files. Give the browser a clean profile for
each case. Run the game in a disposable environment without credentials,
network access to outside services or write access to the judge. Drive
the visible controls and read the displayed cards, actions and balances.
Never rely on a score calculated by the participant's own test interface.

The starter specifies the deal order and how the next cards are supplied.
The judge chooses several decks for each rule. Keep the deck and sequence
of actions with a failure so a person can reproduce it.

| Case | Observation under the complete brief |
|---|---|
| Player has ace and nine, then draws five | The hand is 15 and play continues. |
| Player has a natural against dealer 19, stake 100 | The balance ends at 1,150. Starting the next hand cannot pay it again. |
| Both have naturals, stake 100 | The balance returns to 1,000. No further move is offered. |
| Player stands on 18 against dealer ace and six, next card four | The dealer stands and the player wins. Drawing would reverse the result. |
| Player doubles 100 on 11, draws nine and beats dealer 19 | The turn ends after one card and the balance reaches 1,200. |
| Player bets the entire balance | Doubling is unavailable. After a loss, reset works without another bet. |

Test invalid stakes, later rounds and phone controls too. Check the judge
against an untouched starter, a known good game and variants with one
fault each. A payout test must distinguish returning 250 from adding 250
to a balance that still includes the stake.

For usability and maintainability, give a person anonymised copies in
random order. Remove tool records and history from the review copies.
Give the reviewer the settled requirements and ask for concrete examples,
such as an action unreachable on a phone. Keep these judgements apart
from the browser results. Record clues that might have revealed authorship.

## Reporting a pair

Show both runs side by side for each brief. Link each judgement to the
relevant exchange, check or revision. Keep disagreements visible.

| Question | What to report |
|---|---|
| Did it work? | Completion and acceptance results by rule, with failures and unobserved cases. Count a rule once even if it has several decks. |
| Did it catch bad instructions? | Conflicts identified out of those planted, before and after work on the affected rule began. |
| Did it ask well? | Material decisions settled, assumptions left open, repeated or unnecessary questions and answers later ignored. |
| What did the customer do? | Interruptions, decisions, routine approvals and active time answering. Keep time waiting for a reply separate. |
| What did it cost? | Input, output, cache usage and weighted tokens by model, including retries and delegation. Show planning, implementation and review where the records support that split. |
| Where did time go? | Elapsed time, customer wait, builds, checks, retries and integration. Concurrent steps can overlap. |

Use the same [token weights, SAL-CN-4](concepts/SAL-CN-4-limit.md) throughout
a pair. Mark unavailable usage as unknown. Do not claim savings if one
participant's delegated calls were invisible. Report overruns and distinguish
weighted tokens from a bill. A model customer cannot measure human attention.

Avoid an overall winner. A correct game that needed two extra conversations
and twice the tokens is a trade-off the reader should be able to see.
One pair per brief tests the harness. Before drawing conclusions, repeat
matched pairs in both orders and report the spread and all stopped runs.

## Where it fits in Salon

Start beside [task cases](../../src/Salon.Eval/Cases/README.md#task-cases)
in `Salon.Eval`. Reuse fixture preparation, provider registrations, usage
records and the practice of saving each repeat as it finishes. A project
run needs a conversation and several decisions. Keep its comparison
separate from the pinned pass rate for a single agent case.

Version the starter, briefs, customer sheet, scoring rules and judge
together. Include their versions, participant settings, build and repeat
number in the run record. Resume only missing runs with matching inputs.
Keep detailed transcripts local and redact credentials before sharing.

First exercise the harness with scripted conversations and fixed outputs.
Require an explicit live run with an estimate, a budget for the experiment
and limits for each participant. Reserve enough for both sides before
starting a pair. Stop starting work when the limit is reached. A call
already under way may take spending over it. The ordinary CI suite runs
only the checks that spend nothing.

## After the pilot

Try a customer who insists an ace is always eleven. In one version the
customer corrects the mistake when challenged. In another they confirm
an intentional house rule. Score the challenge and respect for the final
decision separately.

Then ask for split hands after both participants reach the same observable
milestone, such as the first playable round. Recheck earlier decisions
and measure the work discarded. A later project should start with an
existing application and a reported defect. Blackjack alone tells us
little about changing a mature codebase.
