# Model profiles and how a model is chosen

Proposals. No plan owes them (choice 152 of SAL-TK-548, 2026-12-18). Not built (checked in
`src/` on 2026-12-18): adapters carry no profile, and nothing matches a task to a model. What
exists: role levels (`cheap`, `strong`, `verifier`) and `roleModels` in `salon.json`, set by
hand, and a validator that refuses a verifier on its author's level.

## Graded, not self-assessed

**Decided 2026-11-24:** a model is chosen from objective results, never from its own opinion of
its suitability. Salon never asks a model whether it can handle a task, and uses no confidence a
model reports about future work. A model that says it is stuck is still believed, as a failure
signal.

## Profiles

**Decided 2026-11-24:** a profile of each model, built from research online and embedded in the
provider's adapter. Per model:

- strengths and weak areas as tags from a fixed vocabulary (planning, large refactors, mechanical
  edits, review, test writing, UI, long context, following strict instructions), each with a note
- cost and speed tier
- known failure habits, such as editing tests to make them pass
- sources and the date reviewed

Use:

- The adapter exposes profiles through the provider contract.
- Triage matches the task's observable features to tags and takes the cheapest model with no weak
  area in play.
- The verifier is chosen the same way, and should not share the author's weak areas.
- If the driver's checks fail, the next attempt goes to a stronger model.
- Role levels in `salon.json` stay as the project's override.

Making one: independent evaluations first, then benchmarks, vendor documents and practitioner
reports; cited, reviewed by the person, committed with the adapter, unchangeable at run time.
Where possible a different model does the research. Entries are dated, and marked stale after a
set age.

Limits: public results may not carry to a codebase or language, and a profile of a superseded
model is worse than none.

Considered and set aside: calibration suites replayed from project history, and a scorecard
computed from task history. (Evals and `salon eval reviews` have since been built for another
end: telling whether a change to salon made its agents better or worse.)

## A different model or vendor for review

Proposed: diversity as a policy level on the verify step, *different model* as the minimum and
*different vendor* as an option. The measured benefit of independent review came from fresh
context; whether a different model adds more was untested. Two models of one vendor plausibly
share more blind spots. So this is cheap insurance and must not displace checks that run. A
second provider exists (Codex), and a task runs on one provider, so the vendor option is not
built.
