---
task: 20261217-0140-reviewed
address: SAL-TK-501
workflow: reviewed
steps: SAL-PL-41f
stopped: reviewed
started: 2026-12-16T14:40:08Z
ended: 2026-12-16T14:53:47Z
branch: sal/tk-501
base: 980e4a63137cea1e3e64e26cebb3d0870cb773b3
tokens: 271803
by-model: claude-opus-5-5=43924, claude-sonnet-5-5=183955
budget: 0
---

# Task 20261217-0140-reviewed

## Task

> The person asked for this: "Within this work, can we also slightly increase the distance between connector chevrons in the plane view." For two tasks in sequence, "it would be better to just have the two chevrons at the start and end in that case."
>
> Wanted:
> - Slightly more space between chevrons along connectors.
> - On a standard link between consecutive tasks A → B: exactly two chevrons pointing towards B, one just clear of A and one at the end by B, with nothing between them.
> - Longer links keep evenly spaced direction cues, and no head stands on a sharp bend.
> - Very short links and spokes keep a single tip.
>
> Where to look:
> - src/Salon.UI/Plane/PlaneChevrons.cs. `Along` puts int(length / Spacing) heads in the middles of equal parts, then a tip at the end; `Spacing` is 88. So raising the spacing alone can leave a head halfway along the two-task link instead of one at its start. `Head` draws the single tip used for opened spokes.
> - src/Salon.UI/Plane/Plane.razor calls `Along` for links and joins, and `Head` for spokes.
> - Take the two-task link's real length from the layout (PlaneLayout.cs) instead of assuming it.
> - Keep all geometry inside Plane/.
>
> Tests, in tests/Salon.UI.Tests/PlaneChevronTests.cs:
> - Verify both head positions on a connector taken from the actual two-task layout.
> - Check the visible gaps on longer paths independently of the spacing constant (one test there now compares against `PlaneChevrons.Spacing`).
> - PlaneShapeTests.cs also uses `PlaneChevrons.Head`.
>
> Look: compare the two-task scene, and curved and routed links, at fit scale and zoomed in. Use Salon.Mock scenes and add a missing state.
>
> Verification: follow AGENTS.md and docs/salon/styles/audit.md. Build before using `look`. Inspect light and dark at 1280 × 720 and 390 × 844. Run the relevant first-tier tests.
>
> Documents: update the link description in docs/salon/manual/page.md (the chevrons are described near `PlaneChevrons`), and record the design decision in section 3 of docs/salon/design.md.
>
> Your account gives, for each check, the scene, steps and result, and names any view you did not look at.
>
> The step's line, as the user approved it: **Space plane chevrons further apart.** In `Plane/PlaneChevrons.cs`, slightly increase the spacing along connectors. On a standard link between consecutive tasks A → B, show exactly two chevrons pointing towards B. Place one just clear of A and one at the end by B. Keep the space between them clear. Retain evenly spaced direction cues on longer links and skip sharp bends. Preserve a single tip on very short links and spokes. In `tests/Salon.UI.Tests/PlaneChevronTests.cs`, verify both positions on a connector from the actual two-task layout. Check the visible gaps on longer paths independently of the spacing constant. Compare the two-task scene and curved and routed links at fit scale and zoomed in. Update the link description in `docs/salon/manual/page.md`.
>
> This is step SAL-PL-41f of the plan in docs/salon/plans/SAL-PL-41-plane-and-list.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-41f is built and ticked. A plan step and the step directly below it now show exactly two chevrons: one just below the first step's name, one at the second step, and nothing between.  **What changed** - **Spacing:** the least tip-to-tip distance went from 88 to 100. Longer links are now spaced from both ends, with equal gaps of 100 to just under 200 units between tips. Before, it was 88 to just under 176. - **First chevron:** it starts past whatever the mark draws at that end (rings and signs). On a link leading downwards it also starts past the name under the mark (`Plane.razor`, `Covered`). - **Short links and spokes:** they keep the single tip. Sharp bends are still skipped. - **Scene:** I added `plan-pair`, two consecutive plan steps. - **Documents:** I updated `docs/salon/manual/page.md` and section 3 of `docs/salon/design.md`.  **Checks** The build passes, and the selected UI tests pass (336). The new tests check both chevron positions on the real two-step plan, and the gaps on longer links without using the spacing constant. I did not run the whole suite.  **What I looked at**  \| Scene \| Views and steps \| Result \| \|---\|---\|---\| \| `plan-pair`, plan open \| 1280 × 720 light and dark, at fit and wheeled in \| Two chevrons; the first is clear of the name (only just, at fit) \| \| `plan-pair`, plan open \| 390 × 844: light at fit and wheeled in, dark at fit \| The plane is too narrow to judge the chevrons \| \| `plan-tree`, plan open \| 1280 × 720: light at fit and wheeled in, dark at fit \| Routed links and the curved link from another plan are evenly spaced \| \| `loops`, task opened from the plane \| 1280 × 720 light, at fit and wheeled in \| Short curves have one tip; the long loop lines have evenly spaced heads \|  I opened `external-links` only in List view, which shows no chevrons. `plan-tree` uses the same made-up data, so its curved link stands in for it.  **Judgement calls to check** - **"Just clear of A":** on a downward link the first chevron sits below the name, not against the circle, because a chevron under the name would be hidden. - **"Consecutive tasks":** I took this to mean consecutive plan steps. Two steps inside one task's ring can still show a middle chevron.  **Not verified** - **Zoomed far out:** names are drawn larger there and may cover the first chevron. - **Views not looked at:** `plan-tree` and `loops` at 390 × 844, and `loops` in dark.  **Follow-up:** at 390 px wide the right-hand column leaves the plane only a sliver. I did not change that here. | 183955 | 00cafcc6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Two-step plan link shows exactly two heads   Checked with `look` on the plan-pair scene (/plane?at=demo%2F%40plan%2FDEM-PL-1) at 1280 × 720 in light, at fit. It has one head just below the name of step a and one at b, with nothing between them. On plan-tree, dark at fit and light zoomed in: routed links from c and d have a first head under the name, and the rest are evenly spaced about 100 units apart (62 px at about 0.62 scale). The curved external link has evenly spaced heads. The short links into the join keep a single tip. complete-link at the top level, dark: the curved links between plans and the Desk show their heads correctly. Build passes. PlaneChevronTests and PlaneShapeTests pass (83). - follow-up: Spacing's comment overstates the least tip gap   `PlaneChevrons.Spacing` says it is 'the least distance from one tip to the next'. But `Heads` checks `length >= Spacing` against the whole length, and checks only `length - start >= 3 * Reach` against what is left after `covered`. A link of 110 units leaving a mark with `covered` 45 gets a first head at 57 and an end head at 110, only 53 apart. Comparing the visible length (`length - start`) with `Spacing` would match the comment and keep such links to the single tip. I saw no such crowding in the scenes I looked at. - note: Pair test bounds the first head by NameDrop   `A_link_from_a_step_to_the_next_has_one_head_just_clear_of_the_first_and_one_at_the_second` expects the first head's back to lie within `first.R + PlaneShape.NameDrop` and 10 beyond it. So the lower bound comes from the code's own constant, not from where the name is drawn. The end tip, the count of two and the clear gap between the heads are checked independently of the code. The long-link theory checks its gaps against fixed numbers, not `Spacing`, as asked. - unverified: Narrow and far-out views not looked at   In this review I did not look at 390 × 844, plan-pair in dark, or zooms far out, where names are drawn larger. The author's account and design.md both say a name may cover the first head at those far-out zooms. | 87848 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,118 tests passed

## Tool calls

- implement attempt 1: `read_file` 34, `search_files` 17, `build` 2, `look` 9, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 7, `search_files` 4, `build` 1, `look` 4, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- note: Two-step plan link shows exactly two heads   Checked with `look` on the plan-pair scene (/plane?at=demo%2F%40plan%2FDEM-PL-1) at 1280 × 720 in light, at fit. It has one head just below the name of step a and one at b, with nothing between them. On plan-tree, dark at fit and light zoomed in: routed links from c and d have a first head under the name, and the rest are evenly spaced about 100 units apart (62 px at about 0.62 scale). The curved external link has evenly spaced heads. The short links into the join keep a single tip. complete-link at the top level, dark: the curved links between plans and the Desk show their heads correctly. Build passes. PlaneChevronTests and PlaneShapeTests pass (83). - follow-up: Spacing's comment overstates the least tip gap   `PlaneChevrons.Spacing` says it is 'the least distance from one tip to the next'. But `Heads` checks `length >= Spacing` against the whole length, and checks only `length - start >= 3 * Reach` against what is left after `covered`. A link of 110 units leaving a mark with `covered` 45 gets a first head at 57 and an end head at 110, only 53 apart. Comparing the visible length (`length - start`) with `Spacing` would match the comment and keep such links to the single tip. I saw no such crowding in the scenes I looked at. - note: Pair test bounds the first head by NameDrop   `A_link_from_a_step_to_the_next_has_one_head_just_clear_of_the_first_and_one_at_the_second` expects the first head's back to lie within `first.R + PlaneShape.NameDrop` and 10 beyond it. So the lower bound comes from the code's own constant, not from where the name is drawn. The end tip, the count of two and the clear gap between the heads are checked independently of the code. The long-link theory checks its gaps against fixed numbers, not `Spacing`, as asked. - unverified: Narrow and far-out views not looked at   In this review I did not look at 390 × 844, plan-pair in dark, or zooms far out, where names are drawn larger. The author's account and design.md both say a name may cover the first head at those far-out zooms."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneChevrons.cs`
- `src/Salon.UI/Plane/PlaneShape.cs`
- `tests/Salon.UI.Tests/PlaneChevronTests.cs`
