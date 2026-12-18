---
task: none
date: 2026-12-19
by hand: the person and Claude Code, looking into SAL-PL-50 and SAL-PL-51 after the usage limit
---

# SAL-PL-50 and SAL-PL-51 waited an hour, and looked hung

The person: "We are past the usage limit time - did PL-50 and PL-51 recover? They seem hung with
no way to resume." (2026-12-19)

Neither plan was stopped. From 01:20 to 02:23 each waited, in turn, on four things:

1. Both owners' turns failed at the provider's limit at 01:20 and 01:48 ("You've hit your 5-hour
   limit · resets 2am"). The turns were given again at 02:03 and briefed SAL-PL-50g and SAL-PL-51j.
2. More than three of salon's tasks were running (SAL-TK-577, 578, 580 and 581), so no step had a
   free place.
3. Main then moved about eight times between 02:10 and 02:23: three merges of tasks, two plans and
   address commits. Before each start, both plans took main in and ran build and test, about four
   minutes, up to 02:19. After that only paths the checks ignore changed, and the checks were carried.
4. At 02:23 SAL-PL-51e and 51j started as SAL-TK-583 and 584, which filled the three places, and
   SAL-PL-50g waits for one.

## Friction

**A plan whose owner is at the provider's limit says it waits for the owner's brief.**
`PlanDoing` has words for a full repository, checks after main moved and a brief not given, but
none for an owner whose turn failed at the limit, so the plan said "Waiting for the owner's brief"
for 40 minutes, with nothing to say when it would go on or that nobody needed to act.
Tracked by: SAL-TK-585 (`20261219-0226-reviewed`).

**A waiting plan looks hung.** Each wait above is one where the plan goes on by itself, so the
page offers no move, and the person read that as hung with no way to resume. What a plan waits on,
and when it should go on, are not in sight where the person looks.
Tracked by: SAL-TK-585 (`20261219-0226-reviewed`).

**Main moving holds every plan's next step.** Each move of main is taken in and checked before a
step starts, and a merge of a task is several commits.
Tracked by: SAL-TK-582, which takes main in at most once every half hour before a step.
