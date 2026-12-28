# Plane layout: connected plans stand close together

At the top of the plane, plans joined by a drawn line stand visibly closer to each other than to anything they have nothing to do with, and the lines between them are short. The person asked in feedback 14, taken up on 2026-12-29: "In the plane, sort connected plans and tasks closer together."

**What "tasks" covers.** No task of no plan can stand in a group, because the top draws no line to or from one. A step that waits on a task or on a whole plan draws no line either. The plan adds no kind of line. A task inside a plan is already in that plan's mark. The words "connected plans and tasks" therefore come to plans whose steps wait on one another's steps.

Territory: src/Salon.UI/**, src/Salon.Mock/**, tests/Salon.UI.Tests/**, docs/salon/styles/layout.md, docs/salon/manual/page.md

Icon: 🧲

Specialist: friction

## What is there already

Read on 2026-12-29 at `7f4c6e233360`. Nothing was measured on the page.

- `PlaneLayout.Place` in `src/Salon.UI/Plane/PlaneLayout.cs` gives a repository's marks their places. The plans and the tasks of no plan that stay go through `InOrder` and then `Circles`.
- `InOrder` puts the marks in order of age. It puts plans that wait on one another, directly or through others, side by side, each after those it waits on. It does not look at how long the lines get.
- `Circles` uses as few circles as hold the marks. The circles are `CircleStep` (420) apart. A circle holds one mark for each `CirclePitch` (440) of its length. Each circle is filled in the same proportion, and its marks are spread evenly. A group therefore looks like any other marks, and a group is cut where its circle ends.
- `InOrder` takes its waits from the links that are `BetweenSteps` and not `Done`. `BetweenSteps` takes `ComesBefore` and `Holds` links between two plan steps. `Links` in `src/Salon.UI/Plane/Plane.razor` draws one line at the top for the waits of one plan's steps on another's.
- `src/Salon.Core/WorldView.cs` makes no other link that leaves a task or a plan. Its `HandsOverTo`, `Reviews` and `SendsBack` links run inside one task.
- A step's wait on a task or a whole plan is an `After` with no letter (`src/Salon.Core/Addresses.cs`). `src/Salon.Core/PlanView.cs` leaves such a wait out of `After` and `AfterElsewhere`, so the plane never sees the wait.
- `Around` in `PlaneLayout.cs` bends a line at the top round marks and keeps the line out of the doughnut.
- `src/Salon.Mock/Scenes.cs` has no scene with many marks and waits between plans. `waiting-plans` has nine plans and four tasks of no plan. `crowded-repository`, `thirty-live` and `fifty-live` draw no line at the top.
- `tests/Salon.UI.Tests/PlaneLayoutTests.cs` holds the rules of the outer circles, with the helpers `Waiting` and `InPlaces`.

## Rules given up

The person approved these rules with SAL-PL-96n. The request of 2026-12-29 gives the rules up on purpose.

- "Spread evenly round each circle" no longer holds where a circle or its neighbour holds a group.
- "Each plan after those it waits on" gives way inside a group where the order makes lines longer. The arrowheads show the direction.
- "The oldest innermost" stays for groups and unconnected marks, a group counting by its oldest member. Inside a group closeness goes before age.

## Decided

- On 2026-12-29 the person gave the idea: "In the plane, sort connected plans and tasks closer together."
- The request of 2026-12-29: "Within a group, marks stand at about the least distance that still leaves room for marks, labels and arrowheads. The room left over goes between groups and unconnected marks, so that a group can be seen as one."
- The request of 2026-12-29: "a plan that several wait on stands among them, and a group may use places side by side on two neighbouring circles." "A group that fits whole on a circle is not cut by the end of the one before."
- The request of 2026-12-29: "The method is a fixed calculation with one result for one world, whatever order the world is given in. It is not a simulation and keeps no history."
- The request of 2026-12-29 keeps these rules: concentric circles round the Desk, the same at every width; the doughnut as it is; zoom, selection and a change of state that ends nothing move no mark; no mark or label on another and no label under 12 pixels; links that bend round marks and stay out of the doughnut and its names; as few circles as hold the marks; unchanged scenes inside a plan, a step and a task.
- The request of 2026-12-29: "What counts as connected stays what the top draws a line for, so that groups and lines agree. No new kind of line is added."

## The author's choices

- **Two distances.** A joined pair stands at most 560 units apart, centre to centre. A mark outside a group stands at least 600 units from every mark of the group, on the same circle and across circles. Neighbours on a circle are 435 to 440 apart, a mark straight outward is 420 away, and the next mark along on the outer circle is about 550 away. The clear space between two marks' edges is then about 275 inside a group and at least 440 round it. The distances were worked out from the constants and not seen on the page, so SAL-PL-106a may change them by looking. The least distance round a group stays greater than the longest joined distance.
- **Where 560 cannot hold.** A plan that many wait on cannot have every one of them beside it. The group is then still whole: each of its marks is reached from each other one by steps of at most 560 between its marks. The limit on a joined pair is tested in `waiting-plans` and the new scene, where the limit can hold.
- **A circle more.** The wider room round groups counts in what a circle holds. A repository with several groups that is nearly full may therefore take one more circle a few marks sooner than today. From two circles to three, the picture on a phone becomes about a fifth smaller. The plan takes the smaller picture, because a group that cannot be seen is the fault to be mended. The room round a group does not shrink to save a circle. The new scene and `waiting-plans` stay on two circles, as many as today.
- **Age gives way to a circle.** A group that does not fit in what is left of a circle moves whole to places further out, or stands across two neighbouring circles. Where the room left behind would cost one circle more, a younger unconnected mark that fits takes the room. The age order gives way only then.
- **A second circle is never added for a group's shape.** A group uses two neighbouring circles only where the repository's marks need both circles. A group too large for two circles takes more neighbouring circles.
- **Which arrangement wins.** Of the arrangements of a group, the fewest joined pairs whose straight line runs through a third mark wins. Then the least total length of the joined pairs, then the least longest one, then each plan clockwise after those it waits on, then age.
- **No group, no change.** A repository with no connected plans is drawn exactly as today. `crowded-repository`, `thirty-live` and `fifty-live` draw no line, so those scenes keep their pictures.
- **One large step.** The layout, the scene, the tests and the two documents change together and share the same files.
- **No wait on other plans.** SAL-PL-98, SAL-PL-102, SAL-PL-103 and SAL-PL-105 list some of the same files. No step text of those plans changes where a mark stands or which lines the top draws, as far as a search of their documents shows.

## Open

Nothing.

## Steps

- [ ] [[a]] {large} **Plane groups connected plans closely.** This step changes where `PlaneLayout.Place` puts the plans and tasks of no plan at the top of the plane (`InOrder` and `Circles` in `src/Salon.UI/Plane/PlaneLayout.cs`). The step defines the two distances of "The author's choices" as constants of `PlaneLayout`. A group is what `InOrder` calls a group today, from the same links. Every joined pair stands at most the first distance apart where the group's shape allows, and every group is whole. Every mark outside a group stands at least the second distance from every mark of the group. A group may take places on two neighbouring circles, so that a plan that several wait on stands among them. A group that fits whole is never cut by the end of a circle. The arrangement of a group is chosen as "Which arrangement wins" says. The room left on a circle is shared between groups and unconnected marks as evenly as the distances let. Groups and unconnected marks fill the circles from the inside by age, and the first stands at the top. The number of circles follows "A circle more", "Age gives way to a circle" and "A second circle is never added for a group's shape". A repository with no group is drawn as today. The places are one fixed calculation from the world alone: the order of nodes and links changes nothing. `PlaneLayout.Of` runs again as the world changes, so the step tries no every-order search for a large group. The doughnut, `Around`, the names and the scenes inside a plan, a step and a task stay. The step adds the scene `connected-work` to `src/Salon.Mock/Scenes.cs`, like `salon` today: a Desk, two Specialists, a Board, fourteen plans and six tasks of no plan. In the scene three plans wait on one, a chain of three and a pair have addresses that alternate, the eleven other marks are unconnected, and the ages of plans and tasks are mixed. Copy `WaitingPlans` for the scene. In `tests/Salon.UI.Tests/PlaneLayoutTests.cs` the step changes three tests and does not remove them. `Plans_and_tasks_share_the_outer_circles_oldest_innermost` holds that groups and unconnected marks are innermost by age, a group counting by its oldest member, and that a world with no waits is spread evenly. `Plans_that_wait_on_one_another_stand_together_each_after_what_it_waits_on` holds that a group is whole, that the plan in the middle of its waits stands between the others, that two chains which meet in one plan do not interleave, and that a turned world gives one picture. `A_group_too_long_for_what_is_left_of_a_circle_goes_on_at_the_nearest_places_of_the_next` holds that a long group stays whole across circles, and that a group that fits is not cut. Copy those tests and `No_link_runs_under_a_mark_among_plans_that_wait_on_one_another`. In `connected-work` and `waiting-plans` the tests catch a joined pair further apart than the first distance, a mark of another group or an unconnected mark nearer a group than the second distance, marks or labels that overlap, more than two circles, and a link under a mark. Other tests catch a mark moved by zoom or selection, and one world that gives two pictures. `docs/salon/styles/layout.md` under "The plane" and `docs/salon/manual/page.md` under "A repository is circles round its Desk" say the new rules and drop the old ones, and `page.md` names `connected-work` among its scenes. The rule of `layout.md` that no kept places exist stays. The account gives the total and the longest length of the drawn lines, before and after, in `connected-work` and `waiting-plans`. The length is that of each `path.link` as `PlaneChevrons.Flatten` follows it. Take the lengths before changing the layout, with a test that is run once and then removed. The author and the reviewer each look at `connected-work`, `waiting-plans`, `external-links`, `crowded-repository`, `fifty-live` and `three-repositories`, at 1280 x 720, 390 x 844 and 2269 x 1307, in light and dark, and say in the account what they saw. The account says in particular whether each group reads as one, whether a repository with no connected plans still looks balanced, and any distance that was changed.
  - Files: `src/Salon.UI/Plane/**`, `src/Salon.Mock/**`, `tests/Salon.UI.Tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: open steps of SAL-PL-98, SAL-PL-102, SAL-PL-103 and SAL-PL-105 change the mock, `layout.md` and `page.md` for other things than where a mark stands at the top, so a merge settles neighbouring edits.
- [ ] [[b]] {after a; gate} **Land the closer groups on the plane.** Judge from the account of SAL-PL-106a whether the drawn lines got shorter in `connected-work` and `waiting-plans`, whether each group read as one at all three window sizes, and whether a repository with no connected plans still looked balanced.
  - Read: account of SAL-PL-106a
- [ ] [[c]] {after b; human} **Look at the plane of salon.** On the installed build, open the plane of the repository `salon` on the computer and on a phone. Say whether plans that wait on one another now read as connected, and whether anything unconnected looks as if it belongs to a group. Where the answer is no, record the result with Fail step and say what you saw.
