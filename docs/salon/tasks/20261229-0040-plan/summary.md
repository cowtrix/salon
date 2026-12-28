---
task: 20261229-0040-plan
address: SAL-TK-1118
workflow: plan
stopped: gate
started: 2026-12-28T13:40:47Z
ended: 2026-12-28T13:48:03Z
branch: sal/tk-1118
base: 7f4c6e2333601afe420f9d7879fe08f83be4680d
tokens: 462103
by-model: claude-opus-5-6=135566, claude-sonnet-5-6=190971
budget: 0
---

# Task 20261229-0040-plan

## Task

> This takes up feedback 14, a design idea the person gave on the plane at repository level (window 2269 x 1307, repository `salon`): "In the plane, sort connected plans and tasks closer together."
>
> **What is to be achieved.** At the top of the plane, plans and tasks joined by a drawn line stand visibly closer to each other than to things they have nothing to do with, and the lines between them are short. This is to hold in a full repository, at every window size.
>
> **What already holds.** SAL-PL-96n made plans that wait on one another a group on neighbouring places (`InOrder` and `Circles` in `src/Salon.UI/Plane/PlaneLayout.cs`; "The plane" in `docs/salon/styles/layout.md`; "A repository is circles round its Desk" in `docs/salon/manual/page.md`). So the order already knows the groups. The causes below were found by reading the code. Nobody has measured them on the page.
>
> 1. **Every mark is spread evenly.** `Circles` divides the whole of each circle by the number of marks on it. Two connected plans therefore stand exactly as far apart as two unrelated ones, and nothing shows a group. All circles are also filled in the same proportion. With the doughnut of `salon` (two Specialists, the Board and the Archive control) the first circle has a radius of 810 and holds 11, and the second has a radius of 1,230 and holds 17. With 18 marks, 7 and 11 stand on them, and neighbours are about 700 units apart where `CirclePitch` allows 440.
> 2. **A group is one line of places.** `InOrder` puts it in the order of its waits, the oldest ready one first, and does not look at how long the lines get. Where several plans wait on one, the last of them stands several places away. In the open plans of `salon` today, SAL-PL-102, SAL-PL-103 and SAL-PL-105 all wait on SAL-PL-98. Two separate chains in one group can also be interleaved.
> 3. **The two circles are not used together.** A group runs along one circle and is cut at its end, even where it would fit whole on the next. A place on the next circle, straight outward, is only 420 units away (`CircleStep`), but the order never uses it on purpose.
>
> **What to change.**
> - Within a group, marks stand at about the least distance that still leaves room for marks, labels and arrowheads. The room left over goes between groups and unconnected marks, so that a group can be seen as one.
> - Within a group, places are chosen so that the drawn lines are short: a plan that several wait on stands among them, and a group may use places side by side on two neighbouring circles.
> - A group that fits whole on a circle is not cut by the end of the one before.
> - The method is a fixed calculation with one result for one world, whatever order the world is given in. It is not a simulation and keeps no history.
>
> **Rules this gives up, on purpose.** Say this plainly in the plan, because the person approved them with SAL-PL-96n:
> - "Spread evenly round each circle" no longer holds.
> - "Each plan after those it waits on" gives way inside a group where it makes lines longer. The arrowheads show the direction.
> - "The oldest innermost" stays for groups and unconnected marks, a group counting by its oldest member. Inside a group closeness goes before age.
>
> **Rules that stay.**
> - Concentric circles round the Desk, the same at every width, and the doughnut as it is.
> - Zoom, selection and a change of state that ends nothing move no mark.
> - No mark or label lies on another, and no label is under 12 pixels.
> - Links bend round marks and stay out of the doughnut and its names.
> - As few circles as hold the marks. If keeping a group whole needs one more circle, weigh that against the smaller picture on a phone and say what was chosen.
> - The scenes inside a plan, a step and a task do not change.
> - What counts as connected stays what the top draws a line for, so that groups and lines agree. No new kind of line is added.
>
> **Tasks of no plan.** The feedback names tasks too. Today the top draws no line to or from a task of no plan, because only waits between steps of plans become links there (`BetweenSteps`). Such a task therefore has nothing to stand close to. Check this. If a task of no plan does have a drawn link, it belongs to the group. If none can, say so in the plan so that the person knows what their words cover. A task inside a plan is already in that plan's mark.
>
> **Scenes.** The review of SAL-PL-96n noted that no mock scene has both many marks and waits between plans: `crowded-repository`, `thirty-live` and `fifty-live` draw no link. Add one with some twenty plans and tasks of no plan and two Specialists, where three plans wait on one, a chain runs beside a pair, and most marks are unconnected. It should look like `salon` today.
>
> **How to tell it is done.**
> - Tests catch a connected pair in the new scene that stands further apart than the chosen limit, a group with an unconnected mark inside it, a gap round a group no wider than those inside it, a group cut although it fits whole on a circle, marks or labels that overlap, a link under a mark, a mark moved by zoom or selection, and one world that gives two pictures.
> - The tests of the old rules in `tests/Salon.UI.Tests/PlaneLayoutTests.cs` are changed to the new ones and not just removed: `Plans_and_tasks_share_the_outer_circles_oldest_innermost`, `Plans_that_wait_on_one_another_stand_together_each_after_what_it_waits_on` and `A_group_too_long_for_what_is_left_of_a_circle_goes_on_at_the_nearest_places_of_the_next`.
> - The account gives the total and the longest length of the drawn lines before and after, in the new scene and in `waiting-plans`.
> - The author and the reviewer each look at the new scene, `waiting-plans`, `external-links`, `crowded-repository`, `fifty-live` and `three-repositories`, at 1280 x 720, 390 x 844 and 2269 x 1307, in light and dark, and say what they saw. A repository with no connected plans must still look balanced.
> - `layout.md` and `page.md` say the new rules and drop the old ones.
> - After the landing, the person looks at the plane of `salon` itself and says whether connected work now reads as connected.
>
> **Size and order.** This is probably one large step, a gate and the person's look. The layout code is in `src/Salon.UI/Plane/PlaneLayout.cs`; scenes are in `src/Salon.Mock/Scenes.cs`. SAL-PL-98, SAL-PL-102, SAL-PL-103 and SAL-PL-105 also list `src/Salon.UI/**` or `docs/salon/styles/layout.md`. From their file lists alone I know of no need to wait for any of them. Check whether one of them changes what the top of the plane draws, and wait only if so.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: The plan is written and reported; I'm giving the final account now.  I wrote `docs/salon/plans/SAL-PL-106-connected-plans-stand-closer.md`, "Plane layout: connected plans stand close together". I changed no code, and I had no questions for you.  **Steps** - `SAL-PL-106a` (large): the new grouping in the plane layout, a mock scene `connected-work` that looks like `salon` today, the changed tests, `layout.md` and `page.md`. It reports line lengths before and after. - `SAL-PL-106b`: a gate, where you judge from that step's account. - `SAL-PL-106c`: you look at the plane of `salon` itself.  **What your words cover:** only plans whose steps wait on another plan's steps can group. - A task of no plan has no drawn line, so it can't belong to a group. - A step waiting on a task or a whole plan draws no line either. The plan adds no new kind of line.  **Choices I made that you may want to change before approving** - **Distances:** joined plans stand at most 560 units apart. Anything outside a group stays at least 600 from it, including marks on the next circle out. - **Phone size:** a nearly full repository with several groups may need another circle a few marks sooner than today. Going from two circles to three makes the picture on a phone about a fifth smaller. I chose that over losing the visible groups. - **Age order:** a younger unconnected mark may stand inside an older group, but only where keeping age order would cost an extra circle. - **No connected plans:** such a repository is drawn exactly as it is today.  I found no need to wait for `SAL-PL-98`, `SAL-PL-102`, `SAL-PL-103` or `SAL-PL-105`. That rests on searching their documents, which showed no change to where marks stand or which lines the top draws.  **Not verified** - Nothing was run or looked at on the page. - The two distances come from the layout's constants. - That the new scene fits on two circles with them is rough arithmetic. `SAL-PL-106a` may change the distances after looking, and must say so.  I haven't run salon's plan check; the `check` step does that next. | 190971 | 86d76f98 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Same file item of 106a leaves out SAL-PL-104d   SAL-PL-104d is open and lists `src/Salon.Mock/Scenes.cs`, `src/Salon.Mock/MockWorld.cs` and `docs/salon/manual/page.md`, which SAL-PL-106a also changes. The `Same file:` item of SAL-PL-106a and the choice "No wait on other plans" name only SAL-PL-98, SAL-PL-102, SAL-PL-103 and SAL-PL-105. SAL-PL-104d adds a scene for a skipped check and changes what `page.md` says of a plan's checks. It changes nothing at the top of the plane, so no wait is needed. The item clears the overlap for salon's check, so only the reason is incomplete. Add SAL-PL-104 to both lists when the plan is next edited. | 271132 |  |

## Texts that judged

- review attempt 1: role `3E357EACC4702827`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 21, `search_files` 28, `list_files` 3, `plan_note` 1
- review attempt 1: `read_file` 18, `search_files` 22, `list_files` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Same file item of 106a leaves out SAL-PL-104d   SAL-PL-104d is open and lists `src/Salon.Mock/Scenes.cs`, `src/Salon.Mock/MockWorld.cs` and `docs/salon/manual/page.md`, which SAL-PL-106a also changes. The `Same file:` item of SAL-PL-106a and the choice "No wait on other plans" name only SAL-PL-98, SAL-PL-102, SAL-PL-103 and SAL-PL-105. SAL-PL-104d adds a scene for a skipped check and changes what `page.md` says of a plan's checks. It changes nothing at the top of the plane, so no wait is needed. The item clears the overlap for salon's check, so only the reason is incomplete. Add SAL-PL-104 to both lists when the plan is next edited."

## Files reported changed

- `docs/salon/plans/SAL-PL-106-connected-plans-stand-closer.md`
